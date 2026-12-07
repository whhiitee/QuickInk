# QuickInk — Design Specification

**Date:** 2026-12-07  
**Project:** QuickInk (modern open-source rewrite of `geovens/gInk`)  
**License:** MIT  
**Target Platform:** Windows 10 / Windows 11 (x64 & arm64), .NET 10 (`net10.0-windows`)

---

## 1. Intent & Why

[`geovens/gInk`](https://github.com/geovens/gInk) popularized ultra-lightweight on-screen annotation on Windows, but its codebase is tied to legacy `.NET Framework`, WinForms, GDI+, and `Microsoft.Ink.dll`. On modern Windows 10/11 systems—especially multi-monitor setups with mixed DPI scaling—this leads to coordinate offsets, blurry rendering, missing modern drawing tools, and maintenance stagnation.

**QuickInk** is a ground-up rewrite designed around a zero-friction **one-key instant annotation** workflow:

1. The app stays quietly in the Windows system tray.
2. **First press of the global hotkey** (default `F9`): transparent hardware-accelerated overlay windows appear instantaneously across all monitors, ready to draw immediately with zero extra clicks.
3. **Second press of the global hotkey**: by default, **all annotations clear immediately and the overlay disappears**, returning full mouse/keyboard control to underlying applications.

## 2. Goals, Non-Goals & Anti-Goals

### Goals
- **Instant 1-key toggle**: Press hotkey → draw immediately → press same hotkey → everything clears and disappears.
- **Mixed-DPI multi-monitor accuracy**: One independent WPF overlay window per physical monitor, Per-Monitor DPI v2 aware, sharing one virtual-screen coordinate space (`AnnotationDocument`).
- **Modern drawing toolkit**:
  - Smooth Pen (Catmull-Rom / quadratic curve smoothing + stylus pressure support)
  - Highlighter (semi-transparent wide ink)
  - Straight Line, Arrow, Rectangle, Ellipse (plus `Shift` lock for straight lines/squares/circles)
  - Laser Pointer (glowing stroke that fades out automatically after ~1.2s)
  - Text Tool (inline floating input committed as crisp vector text)
  - Stroke Eraser (hit-testing whole strokes/shapes)
  - Undo / Redo (`Ctrl+Z` / `Ctrl+Y`), Clear (`C` / `Delete`), Mouse Wheel stroke width adjustment
  - Click-Through Mode (`M`): keep annotations visible while passing mouse events through to windows underneath
  - Quick Screen Snapshot (`S`): copy annotated screen region/desktop to clipboard and save PNG
- **Clean Windows 11 UI**: Compact, draggable floating toolbar (can be minimized or disabled in Settings for pure hotkey-only stealth mode) and a tabbed/clean Settings dialog accessible from the tray icon.
- **Localization**: Built-in English and Russian UI strings.
- **Open-Source Ready**: Clean modular architecture (`QuickInk.Core`, `QuickInk.App`, `QuickInk.Tests`), MIT license, comprehensive `README.md`, `CONTRIBUTING.md`, and GitHub Actions CI/Release workflow.

### Non-Goals
- Cross-platform macOS/Linux support in v1 (Windows-only focus ensures true zero-latency layered overlay & native DPI fidelity).
- Heavy video recording or timeline editing (that belongs in OBS/screen recorders).

### Anti-Goals
- Noticeable startup/activation lag when pressing the hotkey.
- Toolbar stealing focus or forcing the user to click a tool before drawing.
- Blurry text/strokes or shifted cursor coordinates on secondary 125%/150%/200% DPI monitors.

## 3. Architecture

### Solution Structure
- `src/QuickInk.Core/` — Platform-agnostic core library (`net10.0`):
  - **Models**: `AnnotationElement` hierarchy (`StrokeElement`, `ShapeElement`, `TextElement`, `LaserStroke`), `StrokePoint` (X, Y, Pressure), `ToolType`, `PenPreset`, `AppSettings`, `HotkeyBinding`.
  - **Document & History**: `AnnotationDocument` with `Undo()` / `Redo()` / `Clear()` command stack, event notifications, and laser fade pruning.
  - **Geometry & Hit-Testing**: `StrokeSmoother` (Catmull-Rom to Bezier / polyline resampling), `HitTester` (distance-to-segment / shape bounding box hit testing for stroke eraser).
  - **Services**: `SettingsStore` (JSON persistence in `%AppData%\QuickInk\settings.json`), `HotkeyParser` (key + modifier parsing/formatting), `LocalizationService` (EN / RU string provider).
- `src/QuickInk.App/` — WPF + Win32 desktop application (`net10.0-windows`):
  - **Native Interop (`Interop/`)**: Win32 `RegisterHotKey` / `UnregisterHotKey`, `WS_EX_TRANSPARENT` + `WS_EX_TOOLWINDOW` + `WS_EX_NOACTIVATE` for click-through & hiding from Alt+Tab, `GetDpiForMonitor` / `Screen` virtual bounds mapping, Windows startup registry helper, and single-instance named `Mutex` + `EventWaitHandle`.
  - **Overlay Engine (`Overlay/`)**: `OverlayCoordinator` creates one `OverlayWindow` per `Screen`, handles global toggle state (`Hidden` ↔ `Drawing` ↔ `ClickThrough`), routes `AnnotationCanvas` rendering (WPF `DrawingVisual` + `DrawingContext` for fast hardware-accelerated vector rendering without heavy InkCanvas overhead), and renders live preview shapes + fading laser strokes at 60+ fps (`CompositionTarget.Rendering` only while laser strokes exist).
  - **UI (`Views/` & `Controls/`)**:
    - `FloatingToolbarWindow`: compact acrylic-styled floating bar with tool buttons, preset color dots, undo/redo/clear/snapshot/click-through/settings/close.
    - `SettingsWindow`: hotkey recorder, 1-key behavior (`ClearAndExit` vs `KeepOnHide`), toolbar visibility, default tool/width, color presets, startup toggle, language selector.
    - `TrayController`: `NotifyIcon` with double-click to draw, context menu (Start Drawing, Settings, Reset Toolbar Position, Exit).
- `tests/QuickInk.Tests/` — xUnit test suite (`net10.0`):
  - Tests for `AnnotationDocument` undo/redo/clear invariants, `StrokeSmoother`, `HitTester` (strokes, arrows, rects, ellipses, text), `HotkeyBinding` parsing/validation, `SettingsStore` serialization & defaults, `MonitorMapper` coordinate conversion, and laser stroke expiration.

## 4. Key User Flows & Decisions

1. **Hotkey Toggle State Machine**:
   - `Hidden` → `[Hotkey]` → `Drawing` (shows overlays, activates active pen, shows toolbar unless `HideToolbarOnStart == true`).
   - `Drawing` → `[Hotkey]` → if `ClearOnSecondHotkeyPress == true` (default): clears `AnnotationDocument` and hides overlays (`Hidden`); else hides overlays while preserving `AnnotationDocument`.
   - `ClickThrough` → `[Hotkey]` → same as `Drawing`: clears (if configured) and returns to `Hidden`.
   - `Drawing` → `[M]` → `ClickThrough` (sets `WS_EX_TRANSPARENT` on overlays, collapses toolbar to a tiny pass-through pill or hides it, leaves strokes visible).
   - `Drawing` → `[Esc]` → clears & exits to `Hidden` (consistent quick escape).
2. **Coordinate System**:
   - All `AnnotationDocument` coordinates are stored in **virtual screen physical pixels** (or DIPs relative to primary monitor origin—specifically, using **physical screen pixels** from Win32 `POINT` / `Cursor.Position` / `Screen.Bounds` converted cleanly per-window via `VisualTreeHelper.GetDpi(window)`!).
   - Storing coordinates in **physical pixels** and applying `Matrix.Scale(1.0 / dpiScaleX, 1.0 / dpiScaleY)` + `Translate(-monitorBoundsPx.Left, -monitorBoundsPx.Top)` in each monitor's `DrawingVisual` guarantees exact pixel-accurate alignment across mixed-DPI monitors without WPF rounding drift!
3. **Toolbar Focus Handling**:
   - Overlays use `ShowActivated = false` when possible or handle keyboard shortcuts directly on the active overlay while keeping the toolbar non-intrusive.
