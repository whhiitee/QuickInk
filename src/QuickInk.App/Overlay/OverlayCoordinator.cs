using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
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
    private readonly DispatcherTimer _clockTicker;
    private AnnotationDocument? _hookedDocument;
    private FloatingToolbarWindow? _toolbar;
    private bool _laserLoopRunning;

    public DrawingSession Session { get; } = new();
    public AnnotationDocument Document => Session.Current;
    public ExamTimer Timer { get; } = new();
    public AppSettings Settings { get; private set; }
    public OverlayState State { get; private set; } = OverlayState.Hidden;
    public ToolType ActiveTool { get; private set; }
    public AnnotationColor ActiveColor { get; private set; }
    public double PenThickness { get; private set; }
    public double HighlighterThickness { get; private set; }
    public bool DashedLines { get; private set; }

    public AnnotationColor LaserColor =>
        AnnotationColor.FromHexOrDefault(Settings.LaserColorHex, AnnotationColor.LaserPink);

    public TimeSpan LaserFadeDuration =>
        TimeSpan.FromMilliseconds(Settings.LaserFadeMs);

    public event EventHandler<OverlayState>? StateChanged;
    public event EventHandler? ActiveToolOrColorChanged;
    public event EventHandler? DocumentChanged;
    public event EventHandler? OpenSettingsRequested;

    public OverlayCoordinator(AppSettings settings, SettingsStore settingsStore)
    {
        Settings = settings;
        _settingsStore = settingsStore;
        ActiveTool = settings.DefaultTool;
        PenThickness = settings.DefaultThickness;
        HighlighterThickness = settings.HighlighterThickness;
        ActiveColor = GetColorAt(settings.SelectedColorIndex);

        _clockTicker = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTicker.Tick += (_, _) => _toolbar?.UpdateTimer(this);

        HookCurrentDocument();
        Session.CurrentPageChanged += (_, _) => OnPageSwitched();
    }

    public void ToggleFromHotkey()
    {
        if (State == OverlayState.Hidden)
        {
            ShowDrawing();
        }
        else
        {
            if (Settings.ClearOnSecondHotkeyPress)
                ClearAndHide();
            else
                HideOnly();
        }
    }

    public void ShowDrawing()
    {
        EnsureMonitorOverlays();
        ApplyBackgroundToOverlays();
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

        if (Session.HasStash && Session.IsEmpty)
            ShowHudOnAll(LocalizationService.Get("RestoreHint", Settings.Language));

        StateChanged?.Invoke(this, State);
    }

    public void ClearAndHide()
    {
        Session.ResetAndStash();
        HideOnly();
    }

    public bool TryRestorePrevious()
    {
        if (!Session.TryRestoreStash())
            return false;

        ShowHudOnAll(LocalizationService.Get("RestoredToast", Settings.Language));
        return true;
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
        State = nextClickThrough ? OverlayState.ClickThrough : OverlayState.Drawing;

        foreach (var overlay in _overlays)
        {
            overlay.SetClickThrough(nextClickThrough);
            if (!nextClickThrough && overlay.Monitor.IsPrimary)
                overlay.Activate();
        }

        if (!Settings.HideToolbarOnStart)
        {
            EnsureToolbar();
            _toolbar!.ShowAtSavedOrDefault(_overlays);
            _toolbar.SyncState(this);
        }

        StateChanged?.Invoke(this, State);
    }

    public void SetTool(ToolType tool)
    {
        foreach (var overlay in _overlays)
            overlay.CancelPolygon();

        ActiveTool = tool;
        foreach (var overlay in _overlays)
            overlay.UpdateCursorForTool();

        if (tool == ToolType.Polygon)
            ShowHudOnAll(LocalizationService.Get("PolygonHint", Settings.Language));

        _toolbar?.SyncState(this);
        ActiveToolOrColorChanged?.Invoke(this, EventArgs.Empty);
    }

    public void CycleBackground()
    {
        Settings.Background = Settings.Background switch
        {
            BackgroundMode.None => BackgroundMode.Grid,
            BackgroundMode.Grid => BackgroundMode.Notebook,
            BackgroundMode.Notebook => BackgroundMode.Board,
            _ => BackgroundMode.None
        };
        _settingsStore.Save(Settings);
        ApplyBackgroundToOverlays();
        EnsureContrastingColor();

        var bgName = LocalizationService.Get($"Bg{Settings.Background}", Settings.Language);
        ShowHudOnAll(LocalizationService.Format("BackgroundHud", Settings.Language, bgName));
        _toolbar?.SyncState(this);
    }

    public void CycleSheetLayout()
    {
        Settings.SheetLayout = Settings.SheetLayout switch
        {
            SheetLayout.Full => SheetLayout.RightHalf,
            SheetLayout.RightHalf => SheetLayout.LeftHalf,
            _ => SheetLayout.Full
        };
        _settingsStore.Save(Settings);
        ApplyBackgroundToOverlays();

        var layoutName = LocalizationService.Get($"Layout{Settings.SheetLayout}", Settings.Language);
        ShowHudOnAll(LocalizationService.Format("LayoutHud", Settings.Language, layoutName));
        _toolbar?.SyncState(this);
    }

    public void ToggleSnap()
    {
        Settings.SnapToGrid = !Settings.SnapToGrid;
        _settingsStore.Save(Settings);
        ShowHudOnAll(LocalizationService.Get(Settings.SnapToGrid ? "SnapOnHud" : "SnapOffHud", Settings.Language));
        _toolbar?.SyncState(this);
    }

    public void ToggleDashed()
    {
        DashedLines = !DashedLines;
        ShowHudOnAll(LocalizationService.Get(DashedLines ? "DashedOnHud" : "DashedOffHud", Settings.Language));
        _toolbar?.SyncState(this);
    }

    public void NextPage()
    {
        Session.GoToNext();
        ShowHudOnAll(LocalizationService.Format("PageHud", Settings.Language, Session.CurrentIndex + 1, Session.Pages.Count));
    }

    public void PreviousPage()
    {
        Session.GoToPrevious();
        ShowHudOnAll(LocalizationService.Format("PageHud", Settings.Language, Session.CurrentIndex + 1, Session.Pages.Count));
    }

    public void ToggleTimer()
    {
        Timer.Toggle();
        if (Timer.IsRunning)
            _clockTicker.Start();
        else
            _clockTicker.Stop();

        _toolbar?.UpdateTimer(this);
        ShowHudOnAll(LocalizationService.Get(Timer.IsRunning ? "TimerStartedHud" : "TimerPausedHud", Settings.Language));
    }

    public void ResetTimer()
    {
        Timer.Reset();
        _clockTicker.Stop();
        _toolbar?.UpdateTimer(this);
        ShowHudOnAll(LocalizationService.Get("TimerResetHud", Settings.Language));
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

        // Hide HUD pills briefly so snapshot is spotless
        try
        {
            SnapshotService.CaptureMonitor(target, Settings.SaveSnapshotsToPictures);
            ShowHudOnAll(LocalizationService.Get("SnapshotSavedToast", Settings.Language));
        }
        finally
        {
            if (wasToolbarVisible && State != OverlayState.Hidden)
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

        ApplyBackgroundToOverlays();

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
            _toolbar?.UpdateTimer(this);
        }
    }

    public void RequestOpenSettings()
    {
        if (State != OverlayState.Hidden)
            HideOnly();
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
            win.ApplyBackground();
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

    public void ShowHudOnAll(string message)
    {
        foreach (var overlay in _overlays)
            overlay.ShowHud(message);
    }

    private void ApplyBackgroundToOverlays()
    {
        foreach (var overlay in _overlays)
            overlay.ApplyBackground();
    }

    private void EnsureContrastingColor()
    {
        if (Settings.ColorPalette.Count == 0)
            return;

        static double Luminance(AnnotationColor c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;

        var currentLum = Luminance(ActiveColor);
        if (Settings.Background == BackgroundMode.Notebook && currentLum > 200.0)
        {
            var bestIdx = 0;
            var bestLum = double.MaxValue;
            for (var i = 0; i < Settings.ColorPalette.Count; i++)
            {
                var c = GetColorAt(i);
                var lum = Luminance(c);
                if (lum < bestLum)
                {
                    bestLum = lum;
                    bestIdx = i;
                }
            }
            SetColorIndex(bestIdx);
        }
        else if (Settings.Background == BackgroundMode.Board && currentLum < 60.0)
        {
            var bestIdx = 0;
            var bestLum = double.MinValue;
            for (var i = 0; i < Settings.ColorPalette.Count; i++)
            {
                var c = GetColorAt(i);
                var lum = Luminance(c);
                if (lum > bestLum)
                {
                    bestLum = lum;
                    bestIdx = i;
                }
            }
            SetColorIndex(bestIdx);
        }
    }

    private void HookCurrentDocument()
    {
        if (_hookedDocument is not null)
            _hookedDocument.Changed -= OnCurrentDocumentChanged;

        _hookedDocument = Document;
        _hookedDocument.Changed += OnCurrentDocumentChanged;
    }

    private void OnCurrentDocumentChanged(object? sender, EventArgs e)
    {
        DocumentChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnPageSwitched()
    {
        HookCurrentDocument();
        foreach (var overlay in _overlays)
        {
            overlay.CancelPolygon();
            overlay.AttachDocument(Document, LaserFadeDuration);
        }
        DocumentChanged?.Invoke(this, EventArgs.Empty);
        _toolbar?.SyncState(this);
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
        _clockTicker.Stop();
        StopLaserLoop();
        _toolbar?.Close();
        foreach (var overlay in _overlays)
            overlay.Close();
        _overlays.Clear();
    }
}
