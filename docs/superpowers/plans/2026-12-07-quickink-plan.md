# QuickInk Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build QuickInk, a modern, Per-Monitor DPI v2 aware Windows on-screen annotation tool in .NET 10 + WPF with instant 1-key draw/clear-and-exit toggle, full modern drawing tools, unit tests, and publish it open-source on GitHub.

**Architecture:** Split into `QuickInk.Core` (platform-independent models, virtual-pixel coordinate math, Catmull-Rom smoothing, hit-testing, undo/redo `AnnotationDocument`, JSON settings store, hotkey parser, EN/RU localization), `QuickInk.App` (WPF per-monitor transparent overlay windows, Win32 global hotkey + click-through interop, floating Win11 toolbar, system tray, settings UI, snapshot capture), and `QuickInk.Tests` (xUnit suite).

**Tech Stack:** C# 13, .NET 10 (`net10.0` / `net10.0-windows`), WPF, Win32 P/Invoke, `System.Windows.Forms.NotifyIcon` (tray only), xUnit, GitHub Actions.

**Spec:** [2026-12-07-quickink-design.md](../../specs/2026-12-07-quickink-design.md)

## Global Constraints
- Target framework: `net10.0` for `QuickInk.Core` and `QuickInk.Tests`; `net10.0-windows` (`UseWPF=true`, `UseWindowsForms=true`) for `QuickInk.App`.
- Per-Monitor DPI v2 declared in `app.manifest`.
- Virtual-screen physical pixel coordinates stored in `AnnotationDocument`; each monitor overlay transforms to its local DIP space.
- Zero external heavy UI frameworks; clean self-contained code and MIT license.
- First hotkey press activates drawing immediately; second hotkey press clears & hides by default.

## Review Focus
- Mixed-DPI multi-monitor coordinates: strokes drawn across monitor boundaries or on a 150% DPI secondary monitor must align 1:1 with cursor position.
- Laser pointer timer lifecycle: `CompositionTarget.Rendering` or frame timer must automatically stop when no active laser strokes remain so idle CPU stays near 0%.
- Corrupted or missing `settings.json`: `SettingsStore.Load()` must fall back cleanly to defaults without crashing on startup.
- Global hotkey registration conflicts (e.g., another app holds `F9`): show non-fatal tray notification and allow changing the hotkey in Settings.
- Re-entrancy / double-launch: second launch of `QuickInk.exe` must signal the running instance to toggle drawing instead of failing or opening duplicate tray icons.

---

### Task 1: Solution Scaffolding & Core Models (`QuickInk.Core`)
- Create `QuickInk.slnx` / `.sln`, `.gitignore`, `LICENSE` (MIT), `src/QuickInk.Core/QuickInk.Core.csproj`, `src/QuickInk.App/QuickInk.App.csproj`, `tests/QuickInk.Tests/QuickInk.Tests.csproj`.
- Implement core models in `QuickInk.Core`:
  - `ToolType`, `AnnotationColor`, `StrokePoint`, `AnnotationElement` (`StrokeElement`, `ShapeElement`, `TextElement`, `LaserStroke`), `PenPreset`, `HotkeyBinding`, `AppSettings`.
  - `OverlayState` (`Hidden`, `Drawing`, `ClickThrough`).
- Write unit tests for `HotkeyBinding` parsing/formatting and `AppSettings` defaults.

### Task 2: AnnotationDocument, Undo/Redo & Laser Pruning
- Implement `AnnotationDocument` (`AddElement`, `RemoveElement`, `Undo`, `Redo`, `Clear`, `PruneExpiredLaserStrokes`, `Changed` event).
- Write xUnit tests covering undo/redo stack clearing on new mutations, laser expiration pruning without polluting undo stack, and clear reset.

### Task 3: Geometry, Stroke Smoothing & Hit-Testing
- Implement `StrokeSmoother` (distance filtering + quadratic/Catmull-Rom control point generation and bounding-box calculation).
- Implement `HitTester` (point-to-segment distance for freehand strokes/lines/arrows, rectangle/ellipse border + interior hit test, text bounding box hit test).
- Implement `CoordinateTransform` (virtual physical pixel ↔ monitor-local DIP conversion for mixed DPI monitors).
- Write xUnit tests for smoothing, hit testing across all element types, and mixed-DPI coordinate conversions.

### Task 4: Settings Persistence & Localization (`EN` / `RU`)
- Implement `SettingsStore` (atomic JSON save/load with fallback on malformed JSON or missing file).
- Implement `LocalizationService` with complete English and Russian dictionaries and runtime language switching.
- Write xUnit tests for round-trip settings persistence, corrupted JSON fallback, and key parity between EN and RU translations.

### Task 5: Win32 Native Interop & Single-Instance Coordinator
- Implement `NativeMethods` (`RegisterHotKey`, `UnregisterHotKey`, `GetWindowLong`/`SetWindowLong` for `WS_EX_TRANSPARENT` + `WS_EX_TOOLWINDOW` + `WS_EX_NOACTIVATE`, `MonitorFromPoint`, `GetDpiForMonitor`).
- Implement `MonitorService` (enumerating monitors with physical bounds + DPI scale).
- Implement `SingleInstanceService` (named `Mutex` + `EventWaitHandle` listener to signal existing instance).
- Implement `StartupService` (Windows `HKCU\...\Run` registry toggle).

### Task 6: Per-Monitor Transparent Overlay Engine & Drawing Canvas
- Implement `AnnotationCanvas` (lightweight WPF `FrameworkElement` using `DrawingVisual` + `DrawingContext` for crisp vector rendering of strokes with variable pressure, highlighters, lines, arrows, rectangles, ellipses, text notes, live previews, and fading laser trails).
- Implement `OverlayWindow` (borderless topmost transparent window locked to a single monitor's physical bounds, handling mouse/stylus input, Shift-constrained shapes, mouse-wheel width adjustment, keyboard shortcuts `1-9`, `Ctrl+Z`, `Ctrl+Y`, `C`, `M`, `S`, `Esc`).
- Implement `OverlayCoordinator` managing multi-monitor `OverlayWindow` instances, the 1-key toggle state machine (`Hidden` ↔ `Drawing` ↔ `ClickThrough`), and inline floating `TextBox` for the Text tool.

### Task 7: Floating Win11 Toolbar, System Tray, Snapshot & Settings Window
- Implement `FloatingToolbarWindow` (modern dark translucent pill with drag handle, tools: Pen, Highlighter, Line, Arrow, Rect, Ellipse, Laser, Text, Eraser; preset color swatches; width indicator; Undo, Redo, Clear, Click-Through, Snapshot, Settings, Exit Draw).
- Implement `SnapshotService` (captures virtual desktop or active monitor including annotations to clipboard + optional PNG in `Pictures\QuickInk`).
- Implement `TrayController` (vector-generated crisp tray icon, click/double-click to toggle draw, localized context menu).
- Implement `SettingsWindow` (live Hotkey recorder box, 1-key behavior radio/toggle, toolbar visibility toggle, palette customization, language switcher, startup checkbox).

### Task 8: Verification, Packaging & GitHub Open-Source Release
- Run full `dotnet test` and `dotnet publish` (self-contained or framework-dependent verification).
- Write `README.md` (with badges, feature highlights vs `gInk`, shortcuts table, build guide), `CONTRIBUTING.md`, `.github/workflows/ci-release.yml`.
- Initialize `git`, commit cleanly, create public GitHub repository `whhiitee/QuickInk` via `gh repo create`, push `main`, and verify everything is live.
