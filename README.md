# QuickInk

> **A modern, Per-Monitor DPI v2 aware rewrite of [gInk](https://github.com/geovens/gInk) for Windows 10 & Windows 11, built on .NET 10 and WPF.**

[![Build & Test](https://github.com/whhiitee/QuickInk/actions/workflows/ci-release.yml/badge.svg)](https://github.com/whhiitee/QuickInk/actions/workflows/ci-release.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform: Windows 10/11](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)

**QuickInk** is an ultra-fast, zero-friction on-screen annotation utility designed around a **single-key instant workflow**:

1. **Press `F9`** (or any custom key) → draw immediately anywhere on your screen.
2. **Press `F9` again** → everything clears instantly and disappears, returning full control to your apps.

---

## What's Improved Over `geovens/gInk`

| Feature | Legacy `gInk` | **QuickInk (v2.0)** |
| :--- | :--- | :--- |
| **Runtime & UI** | .NET Framework + WinForms + `Microsoft.Ink.dll` | **.NET 10 LTS + WPF** (DirectX hardware-accelerated vector rendering) |
| **Mixed-DPI Multi-Monitor** | Often blurry or misaligned across 100%/150% displays | **Native Per-Monitor DPI v2** with independent per-display overlays & shared virtual coordinates |
| **One-Key Toggle** | Manual mode switching / toolbar clicks | **Press hotkey → draw immediately; press again → clear & hide** (configurable) |
| **Drawing Tools** | Freehand pen & highlighter only | **Pen, Highlighter, Line, Arrow, Rectangle, Ellipse, Fading Laser Pointer, Text, Stroke Eraser** |
| **Stroke Quality** | Basic GDI+ polyline | **Quadratic Bezier midpoint smoothing** + stylus pressure support |
| **Keyboard Workflow** | Limited | `1–8` tools, `E` eraser, `Shift` snap, `Wheel` thickness, `Ctrl+Z/Y`, `C` clear, `M` click-through, `S` snapshot |
| **Toolbar** | Fixed legacy panel | **Windows 11 dark translucent pill** (draggable, or hideable for pure hotkey-only mode) |
| **Localization** | INI text files | Built-in **English & Russian** UI with instant switching |

---

## Keyboard Shortcuts

### Global
- **`F9`** *(customizable in Settings)* — Toggle drawing overlay (1st press: draw; 2nd press: clear & exit).

### While Drawing
| Shortcut | Action |
| :--- | :--- |
| **`1`** – **`8`** | Select tool: Pen (`1`), Highlighter (`2`), Line (`3`), Arrow (`4`), Rectangle (`5`), Ellipse (`6`), Laser (`7`), Text (`8`) |
| **`E`** | Stroke Eraser |
| **`Shift` + Drag** | Snap Line/Arrow to 45° increments, or Rectangle/Ellipse to 1:1 square/circle |
| **`Mouse Wheel`** | Adjust stroke width |
| **`Right-Click`** | Quick Undo (or cancel active stroke) |
| **`Ctrl+Z` / `Ctrl+Y`** | Undo / Redo |
| **`C` / `Delete`** | Clear canvas (undoable) |
| **`M`** | Toggle **Click-Through** mode (keep annotations visible while clicking underlying apps) |
| **`S`** | Take annotated monitor snapshot to Clipboard (+ `Pictures\QuickInk`) |
| **`Esc`** | Clear all & exit drawing mode |

---

## Building From Source

### Prerequisites
- Windows 10 / Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Build & Run Tests
```powershell
dotnet build -c Release
dotnet test -c Release
```

### Run the App
```powershell
dotnet run --project src/QuickInk.App/QuickInk.App.csproj -c Release
```

### Publish Standalone Executable
```powershell
dotnet publish src/QuickInk.App/QuickInk.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish/win-x64
```

---

## Architecture

- `src/QuickInk.Core/` — Platform-agnostic models (`AnnotationElement`, `HotkeyBinding`, `AppSettings`), `AnnotationDocument` undo/redo command stack, `StrokeSmoother`, `HitTester`, mixed-DPI `CoordinateTransform`, atomic `SettingsStore`, and `LocalizationService`.
- `src/QuickInk.App/` — WPF + Win32 desktop app (`PerMonitorV2` manifest, `GlobalHotkeyService`, `MonitorService`, `AnnotationCanvas` with retained `DrawingVisual`, `OverlayCoordinator`, `FloatingToolbarWindow`, `SettingsWindow`, `TrayController`, `SnapshotService`).
- `tests/QuickInk.Tests/` — xUnit test suite covering document history, smoothing, hit-testing, mixed-DPI coordinate math, hotkey parsing, settings resilience, and localization parity.

---

## License

MIT License — see [LICENSE](LICENSE).  
Originally inspired by [`geovens/gInk`](https://github.com/geovens/gInk) (MIT).
