using System.Windows;
using System.Windows.Media;
using QuickInk.App.Interop;
using QuickInk.App.Services;
using QuickInk.App.Views;
using QuickInk.Core.Document;
using QuickInk.Core.Geometry;
using QuickInk.Core.Models;
using QuickInk.Core.Services;

namespace QuickInk.App.Overlay;

/// <summary>
/// Coordinates per-monitor overlay windows, global toggle state, floating toolbar, and laser decay loop.
/// </summary>
public sealed class OverlayCoordinator : IDisposable
{
    private readonly List<OverlayWindow> _overlays = [];
    private readonly SettingsStore _settingsStore;
    private FloatingToolbarWindow? _toolbar;
    private bool _laserLoopRunning;
    private nint _previousForegroundHwnd;

    public AnnotationDocument Document { get; } = new();
    public AppSettings Settings { get; private set; }
    public OverlayState State { get; private set; } = OverlayState.Hidden;
    public ToolType ActiveTool { get; private set; }
    public AnnotationColor ActiveColor { get; private set; }
    public double PenThickness { get; private set; }
    public double HighlighterThickness { get; private set; }

    public AnnotationColor LaserColor =>
        AnnotationColor.FromHexOrDefault(Settings.LaserColorHex, AnnotationColor.LaserPink);

    public TimeSpan LaserFadeDuration =>
        TimeSpan.FromMilliseconds(Settings.LaserFadeMs);

    public event EventHandler<OverlayState>? StateChanged;
    public event EventHandler? ActiveToolOrColorChanged;
    public event EventHandler? OpenSettingsRequested;

    public OverlayCoordinator(AppSettings settings, SettingsStore settingsStore)
    {
        Settings = settings;
        _settingsStore = settingsStore;
        ActiveTool = settings.DefaultTool;
        PenThickness = settings.DefaultThickness;
        HighlighterThickness = settings.HighlighterThickness;
        ActiveColor = GetColorAt(settings.SelectedColorIndex);
    }

    public void ToggleFromHotkey()
    {
        if (State == OverlayState.Hidden)
        {
            ShowDrawing();
        }
        else
        {
            ToggleClickThrough();
        }
    }

    public void ShowDrawing()
    {
        var fg = NativeMethods.GetForegroundWindow();
        if (fg != nint.Zero && !IsOwnOverlayHwnd(fg))
            _previousForegroundHwnd = fg;

        if (Settings.ClearOnSecondHotkeyPress && (Document.HasAnnotations || Document.CanUndo || Document.CanRedo))
            Document.ResetAll();

        EnsureMonitorOverlays();
        State = OverlayState.Drawing;

        var cursorPos = System.Windows.Forms.Cursor.Position;
        OverlayWindow? primaryFocusTarget = null;

        foreach (var overlay in _overlays)
        {
            var m = overlay.Monitor;
            var containsCursor = cursorPos.X >= m.LeftPx && cursorPos.X < m.LeftPx + m.WidthPx &&
                                 cursorPos.Y >= m.TopPx && cursorPos.Y < m.TopPx + m.HeightPx;
            if (containsCursor || primaryFocusTarget is null && m.IsPrimary)
                primaryFocusTarget = overlay;

            overlay.ShowOverlay(activate: false, clickThrough: false);
        }

        primaryFocusTarget?.ShowOverlay(activate: true, clickThrough: false);

        if (!Settings.HideToolbarOnStart)
        {
            EnsureToolbar();
            _toolbar!.ShowAtSavedOrDefault(_overlays);
            _toolbar.SyncState(this);
        }

        StateChanged?.Invoke(this, State);
    }

    public void ClearAndHide()
    {
        Document.ResetAll();
        HideOnly();
    }

    public void HideOnly()
    {
        StopLaserLoop();
        State = OverlayState.Hidden;

        foreach (var overlay in _overlays)
            overlay.HideOverlay();

        _toolbar?.Hide();
        StateChanged?.Invoke(this, State);
    }

    public void ToggleClickThrough()
    {
        if (State == OverlayState.Hidden)
            return;

        var nextClickThrough = State != OverlayState.ClickThrough;
        if (!nextClickThrough)
        {
            var fg = NativeMethods.GetForegroundWindow();
            if (fg != nint.Zero && !IsOwnOverlayHwnd(fg))
                _previousForegroundHwnd = fg;
        }

        State = nextClickThrough ? OverlayState.ClickThrough : OverlayState.Drawing;

        var targetMonitor = nextClickThrough ? default : GetMonitorUnderCursor();
        OverlayWindow? focusTarget = null;

        foreach (var overlay in _overlays)
        {
            overlay.SetClickThrough(nextClickThrough);
            if (!nextClickThrough && (overlay.Monitor == targetMonitor || (focusTarget is null && overlay.Monitor.IsPrimary)))
                focusTarget = overlay;
        }

        if (nextClickThrough)
        {
            _toolbar?.Hide();
            if (_previousForegroundHwnd != nint.Zero && NativeMethods.IsWindow(_previousForegroundHwnd))
                NativeMethods.SetForegroundWindow(_previousForegroundHwnd);
        }
        else
        {
            if (!Settings.HideToolbarOnStart)
            {
                EnsureToolbar();
                _toolbar!.ShowAtSavedOrDefault(_overlays);
                _toolbar.SyncState(this);
            }
            focusTarget?.ActivateDrawing();
        }

        StateChanged?.Invoke(this, State);
    }

    public void SetTool(ToolType tool)
    {
        ActiveTool = tool;
        foreach (var overlay in _overlays)
            overlay.UpdateCursorForTool();

        _toolbar?.SyncState(this);
        ActiveToolOrColorChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetColorIndex(int index)
    {
        if (index < 0 || index >= Settings.ColorPalette.Count)
            return;

        Settings.SelectedColorIndex = index;
        ActiveColor = GetColorAt(index);

        if (ActiveTool == ToolType.Eraser)
            SetTool(ToolType.Pen);
        else
            _toolbar?.SyncState(this);

        ActiveToolOrColorChanged?.Invoke(this, EventArgs.Empty);
    }

    public void AdjustThickness(double delta)
    {
        if (ActiveTool == ToolType.Highlighter)
        {
            HighlighterThickness = Math.Clamp(HighlighterThickness + delta * 2.0, 6.0, 72.0);
            ShowHudOnAll(LocalizationService.Format("ThicknessHud", Settings.Language, (int)Math.Round(HighlighterThickness)));
        }
        else
        {
            PenThickness = Math.Clamp(PenThickness + delta, 1.0, 48.0);
            ShowHudOnAll(LocalizationService.Format("ThicknessHud", Settings.Language, (int)Math.Round(PenThickness)));
        }

        _toolbar?.SyncState(this);
    }

    public void AddLaserStroke(LaserStroke stroke)
    {
        Document.AddLaserStroke(stroke);
        StartLaserLoop();
    }

    public void TakeSnapshot(MonitorBounds? preferredMonitor = null)
    {
        EnsureMonitorOverlays();
        var target = preferredMonitor ?? GetMonitorUnderCursor();

        var wasToolbarVisible = _toolbar?.IsVisible == true;
        if (wasToolbarVisible)
            _toolbar!.Hide();

        try
        {
            SnapshotService.CaptureMonitor(target, Settings.SaveSnapshotsToPictures);
            ShowHudOnAll(LocalizationService.Get("SnapshotSavedToast", Settings.Language));
        }
        finally
        {
            if (wasToolbarVisible && State == OverlayState.Drawing)
                _toolbar?.Show();
        }
    }

    public void ResetToolbarPosition()
    {
        Settings.ToolbarX = null;
        Settings.ToolbarY = null;
        _settingsStore.Save(Settings);
        if (_toolbar is not null && State == OverlayState.Drawing && !Settings.HideToolbarOnStart)
            _toolbar.ShowAtSavedOrDefault(_overlays);
    }

    public void ApplySettings(AppSettings updated)
    {
        Settings = updated;
        ActiveColor = GetColorAt(updated.SelectedColorIndex);
        PenThickness = updated.DefaultThickness;
        HighlighterThickness = updated.HighlighterThickness;

        foreach (var overlay in _overlays)
            overlay.RefreshLaser(LaserFadeDuration);

        if (State == OverlayState.Drawing)
        {
            if (updated.HideToolbarOnStart)
                _toolbar?.Hide();
            else
            {
                EnsureToolbar();
                _toolbar!.ShowAtSavedOrDefault(_overlays);
                _toolbar.ApplyLocalization(updated.Language);
                _toolbar.SyncState(this);
            }
        }
        else
        {
            _toolbar?.ApplyLocalization(updated.Language);
        }
    }

    public void RequestOpenSettings()
    {
        if (State != OverlayState.Hidden)
            ClearAndHide();
        OpenSettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    private void EnsureMonitorOverlays()
    {
        var monitors = MonitorService.GetMonitors();
        if (_overlays.Count == monitors.Count)
        {
            var allMatch = true;
            for (var i = 0; i < monitors.Count; i++)
            {
                if (_overlays[i].Monitor != monitors[i])
                {
                    allMatch = false;
                    break;
                }
            }
            if (allMatch)
                return;
        }

        foreach (var old in _overlays)
            old.Close();
        _overlays.Clear();

        foreach (var monitor in monitors)
        {
            var win = new OverlayWindow(this, monitor);
            win.AttachDocument(Document, LaserFadeDuration);
            _overlays.Add(win);
        }
    }

    private void EnsureToolbar()
    {
        if (_toolbar is not null)
            return;

        _toolbar = new FloatingToolbarWindow(this, _settingsStore);
    }

    private MonitorBounds GetMonitorUnderCursor()
    {
        var pos = System.Windows.Forms.Cursor.Position;
        foreach (var o in _overlays)
        {
            var m = o.Monitor;
            if (pos.X >= m.LeftPx && pos.X < m.LeftPx + m.WidthPx &&
                pos.Y >= m.TopPx && pos.Y < m.TopPx + m.HeightPx)
                return m;
        }
        return _overlays.FirstOrDefault(o => o.Monitor.IsPrimary)?.Monitor ?? _overlays[0].Monitor;
    }

    private AnnotationColor GetColorAt(int index)
    {
        if (index >= 0 && index < Settings.ColorPalette.Count)
            return AnnotationColor.FromHexOrDefault(Settings.ColorPalette[index], AnnotationColor.Red);
        return AnnotationColor.Red;
    }

    private bool IsOwnOverlayHwnd(nint hwnd)
    {
        foreach (var overlay in _overlays)
        {
            if (new System.Windows.Interop.WindowInteropHelper(overlay).Handle == hwnd)
                return true;
        }
        if (_toolbar is not null && new System.Windows.Interop.WindowInteropHelper(_toolbar).Handle == hwnd)
            return true;
        return false;
    }

    private void ShowHudOnAll(string message)
    {
        foreach (var overlay in _overlays)
            overlay.ShowHud(message);
    }

    private void StartLaserLoop()
    {
        if (_laserLoopRunning)
            return;
        _laserLoopRunning = true;
        CompositionTarget.Rendering += OnLaserFrame;
    }

    private void StopLaserLoop()
    {
        if (!_laserLoopRunning)
            return;
        _laserLoopRunning = false;
        CompositionTarget.Rendering -= OnLaserFrame;
    }

    private void OnLaserFrame(object? sender, EventArgs e)
    {
        var now = DateTimeOffset.UtcNow;
        Document.PruneExpiredLaserStrokes(now, LaserFadeDuration);

        if (Document.LaserStrokes.Count == 0)
        {
            StopLaserLoop();
            foreach (var overlay in _overlays)
                overlay.RefreshLaser(LaserFadeDuration);
            return;
        }

        foreach (var overlay in _overlays)
            overlay.RefreshLaser(LaserFadeDuration);
    }

    public void Dispose()
    {
        StopLaserLoop();
        _toolbar?.Close();
        foreach (var overlay in _overlays)
            overlay.Close();
        _overlays.Clear();
    }
}
