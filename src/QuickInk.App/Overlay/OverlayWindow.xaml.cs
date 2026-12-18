using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using QuickInk.App.Interop;
using QuickInk.Core.Document;
using QuickInk.Core.Geometry;
using QuickInk.Core.Models;
using QuickInk.Core.Services;

namespace QuickInk.App.Overlay;

public partial class OverlayWindow : Window
{
    private static readonly SolidColorBrush HitTestBrush = new(Color.FromArgb(1, 0, 0, 0));

    private readonly OverlayCoordinator _coordinator;
    private readonly DispatcherTimer _hudTimer;
    private MonitorBounds _monitor;

    private bool _isDrawing;
    private readonly List<StrokePoint> _activePoints = [];
    private readonly List<StrokePoint> _polygonVertices = [];
    private StrokePoint _shapeStart;
    private TextBox? _activeTextBox;
    private StrokePoint _textOriginPhysical;

    static OverlayWindow()
    {
        HitTestBrush.Freeze();
    }

    public MonitorBounds Monitor => _monitor;

    public OverlayWindow(OverlayCoordinator coordinator, MonitorBounds monitor)
    {
        _coordinator = coordinator;
        _monitor = monitor;
        InitializeComponent();

        _hudTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) };
        _hudTimer.Tick += (_, _) =>
        {
            _hudTimer.Stop();
            HudPill.Visibility = Visibility.Collapsed;
        };

        SourceInitialized += OnSourceInitialized;
        PreviewMouseLeftButtonDown += OnPointerDown;
        PreviewMouseMove += OnPointerMove;
        PreviewMouseLeftButtonUp += OnPointerUp;
        PreviewMouseRightButtonUp += OnRightMouseUp;
        PreviewMouseWheel += OnWheel;
        PreviewKeyDown += OnOverlayKeyDown;
    }

    public void AttachDocument(AnnotationDocument document, TimeSpan laserFadeDuration)
    {
        CanvasHost.Configure(document, _monitor, laserFadeDuration);
    }

    public void ApplyBackground()
    {
        var s = _coordinator.Settings;
        CanvasHost.SetBackground(s.Background, s.SheetLayout, s.GridCellDip);
    }

    public void UpdateMonitor(MonitorBounds monitor)
    {
        _monitor = monitor;
        ApplyPhysicalBounds();
        CanvasHost.Configure(_coordinator.Document, _monitor, _coordinator.LaserFadeDuration);
    }

    public void ShowOverlay(bool activate, bool clickThrough)
    {
        if (!IsVisible)
            Show();

        ApplyPhysicalBounds();
        SetClickThrough(clickThrough);
        UpdateCursorForTool();
        CanvasHost.RenderNow();

        if (activate && !clickThrough)
        {
            Activate();
            Focus();
        }
    }

    public void HideOverlay()
    {
        CancelActiveInput();
        CancelPolygon();
        DismissTextBox(commit: false);
        CanvasHost.SetMeasureLabel(null, null);
        HudPill.Visibility = Visibility.Collapsed;
        _hudTimer.Stop();
        if (IsVisible)
            Hide();
    }

    public void SetClickThrough(bool enabled)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != nint.Zero)
        {
            var exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            exStyle |= NativeMethods.WS_EX_TOOLWINDOW;

            if (enabled)
            {
                exStyle |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE;
            }
            else
            {
                exStyle &= ~NativeMethods.WS_EX_TRANSPARENT;
                exStyle &= ~NativeMethods.WS_EX_NOACTIVATE;
            }

            NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new nint(exStyle));
        }

        RootGrid.Background = enabled ? Brushes.Transparent : HitTestBrush;
        if (enabled)
        {
            CanvasHost.SetEraserCursor(null);
            ShowHud(LocalizationService.Format(
                "ClickThroughBanner",
                _coordinator.Settings.Language,
                _coordinator.Settings.ToggleHotkey), persistent: true);
        }
        else
        {
            HudPill.Visibility = Visibility.Collapsed;
            _hudTimer.Stop();
            UpdateCursorForTool();
        }
    }

    public void UpdateCursorForTool()
    {
        if (_coordinator.State == OverlayState.ClickThrough)
        {
            Cursor = Cursors.Arrow;
            CanvasHost.SetEraserCursor(null);
            return;
        }

        Cursor = _coordinator.ActiveTool switch
        {
            ToolType.Text => Cursors.IBeam,
            ToolType.Eraser => Cursors.None,
            ToolType.Line or ToolType.Arrow or ToolType.Rectangle or ToolType.Ellipse
                or ToolType.Polygon or ToolType.Axes => Cursors.Cross,
            _ => Cursors.Pen
        };

        if (_coordinator.ActiveTool != ToolType.Eraser)
            CanvasHost.SetEraserCursor(null);
    }

    public void ShowHud(string message, bool persistent = false)
    {
        HudText.Text = message;
        HudPill.Visibility = Visibility.Visible;
        _hudTimer.Stop();
        if (!persistent)
            _hudTimer.Start();
    }

    public void RefreshLaser(TimeSpan duration)
    {
        CanvasHost.UpdateLaserFadeDuration(duration);
        CanvasHost.RenderNow();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new nint(exStyle));
        ApplyPhysicalBounds();
    }

    private void ApplyPhysicalBounds()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == nint.Zero)
            return;

        NativeMethods.SetWindowPos(
            hwnd,
            NativeMethods.HWND_TOPMOST,
            _monitor.LeftPx,
            _monitor.TopPx,
            _monitor.WidthPx,
            _monitor.HeightPx,
            NativeMethods.SWP_NOACTIVATE);
    }

    private void OnPointerDown(object sender, MouseButtonEventArgs e)
    {
        if (_coordinator.State != OverlayState.Drawing)
            return;

        // Allow interacting with inline TextBox without starting a stroke underneath it
        if (_activeTextBox is not null && e.OriginalSource is DependencyObject dep && IsDescendantOf(dep, _activeTextBox))
            return;

        var dip = e.GetPosition(RootGrid);
        var pressure = ReadStylusPressure(e);
        var physical = CoordinateTransform.MonitorDipToPhysical(dip.X, dip.Y, _monitor, pressure);

        if (_coordinator.ActiveTool == ToolType.Text)
        {
            DismissTextBox(commit: true);
            OpenTextBox(dip, physical);
            e.Handled = true;
            return;
        }

        DismissTextBox(commit: true);

        if (_coordinator.ActiveTool == ToolType.Eraser)
        {
            _isDrawing = true;
            CaptureMouse();
            EraseAt(physical);
            e.Handled = true;
            return;
        }

        if (_coordinator.ActiveTool == ToolType.Polygon)
        {
            var v = MaybeSnap(physical);
            if (e.ClickCount >= 2)
            {
                FinishPolygon(closed: _polygonVertices.Count >= 3);
            }
            else if (_polygonVertices.Count >= 3 &&
                     v.DistanceTo(_polygonVertices[0]) <= 12.0 * Math.Max(1.0, _monitor.DpiScaleX))
            {
                FinishPolygon(closed: true);
            }
            else if (_polygonVertices.Count == 0 || _polygonVertices[^1].DistanceTo(v) > 2.0)
            {
                _polygonVertices.Add(v);
                UpdatePolygonPreview(physical);
            }
            e.Handled = true;
            return;
        }

        _isDrawing = true;
        _activePoints.Clear();
        _activePoints.Add(physical);
        _shapeStart = _coordinator.ActiveTool is ToolType.Line or ToolType.Arrow or ToolType.Rectangle
            or ToolType.Ellipse or ToolType.Axes
            ? MaybeSnap(physical)
            : physical;
        CaptureMouse();
        UpdateLivePreview(physical);
        e.Handled = true;
    }

    private void OnPointerMove(object sender, MouseEventArgs e)
    {
        if (_coordinator.State != OverlayState.Drawing)
            return;

        var dip = e.GetPosition(RootGrid);
        var pressure = ReadStylusPressure(e);
        var physical = CoordinateTransform.MonitorDipToPhysical(dip.X, dip.Y, _monitor, pressure);

        if (_coordinator.ActiveTool == ToolType.Eraser)
        {
            CanvasHost.SetEraserCursor(dip, 12.0);
            if (_isDrawing && e.LeftButton == MouseButtonState.Pressed)
                EraseAt(physical);
            return;
        }

        if (_coordinator.ActiveTool == ToolType.Polygon && _polygonVertices.Count > 0)
        {
            UpdatePolygonPreview(physical);
            return;
        }

        if (!_isDrawing)
            return;

        var tool = _coordinator.ActiveTool;
        if (tool is ToolType.Pen or ToolType.Highlighter or ToolType.Laser)
        {
            if (_activePoints.Count == 0 || _activePoints[^1].DistanceTo(physical) >= 1.5)
            {
                _activePoints.Add(physical);
                UpdateLivePreview(physical);
            }
        }
        else
        {
            UpdateLivePreview(physical);
        }
    }

    private void OnPointerUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDrawing)
            return;

        _isDrawing = false;
        if (IsMouseCaptured)
            ReleaseMouseCapture();

        var dip = e.GetPosition(RootGrid);
        var physical = CoordinateTransform.MonitorDipToPhysical(dip.X, dip.Y, _monitor, ReadStylusPressure(e));
        CommitDrawing(physical);
        e.Handled = true;
    }

    private void OnRightMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_coordinator.State != OverlayState.Drawing)
            return;

        if (_isDrawing)
        {
            CancelActiveInput();
        }
        else if (_polygonVertices.Count > 0)
        {
            UndoPolygonVertex();
        }
        else if (_activeTextBox is not null)
        {
            DismissTextBox(commit: false);
        }
        else
        {
            _coordinator.Document.Undo();
        }
        e.Handled = true;
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (_coordinator.State != OverlayState.Drawing)
            return;

        var delta = e.Delta > 0 ? 1.0 : -1.0;
        _coordinator.AdjustThickness(delta);
        e.Handled = true;
    }

    private void OnOverlayKeyDown(object sender, KeyEventArgs e)
    {
        if (_activeTextBox is not null)
            return;

        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);

        if (ctrl && e.Key == Key.Z)
        {
            if (!_coordinator.Document.CanUndo && _coordinator.TryRestorePrevious())
            {
                e.Handled = true;
                return;
            }
            _coordinator.Document.Undo();
            e.Handled = true;
            return;
        }
        if (ctrl && e.Key == Key.Y)
        {
            _coordinator.Document.Redo();
            e.Handled = true;
            return;
        }
        if (ctrl && e.Key == Key.Right)
        {
            _coordinator.NextPage();
            e.Handled = true;
            return;
        }
        if (ctrl && e.Key == Key.Left)
        {
            _coordinator.PreviousPage();
            e.Handled = true;
            return;
        }

        if (_polygonVertices.Count > 0)
        {
            if (e.Key == Key.Enter)
            {
                FinishPolygon(closed: false);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Back)
            {
                UndoPolygonVertex();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Escape)
            {
                CancelPolygon();
                e.Handled = true;
                return;
            }
        }

        switch (e.Key)
        {
            case Key.Escape:
                _coordinator.ClearAndHide();
                e.Handled = true;
                break;
            case Key.D1 or Key.NumPad1:
                _coordinator.SetTool(ToolType.Pen);
                e.Handled = true;
                break;
            case Key.D2 or Key.NumPad2:
                _coordinator.SetTool(ToolType.Highlighter);
                e.Handled = true;
                break;
            case Key.D3 or Key.NumPad3:
                _coordinator.SetTool(ToolType.Line);
                e.Handled = true;
                break;
            case Key.D4 or Key.NumPad4:
                _coordinator.SetTool(ToolType.Arrow);
                e.Handled = true;
                break;
            case Key.D5 or Key.NumPad5:
                _coordinator.SetTool(ToolType.Rectangle);
                e.Handled = true;
                break;
            case Key.D6 or Key.NumPad6:
                _coordinator.SetTool(ToolType.Ellipse);
                e.Handled = true;
                break;
            case Key.D7 or Key.NumPad7:
                _coordinator.SetTool(ToolType.Laser);
                e.Handled = true;
                break;
            case Key.D8 or Key.NumPad8:
                _coordinator.SetTool(ToolType.Text);
                e.Handled = true;
                break;
            case Key.D9 or Key.NumPad9:
                _coordinator.SetTool(ToolType.Polygon);
                e.Handled = true;
                break;
            case Key.D0 or Key.NumPad0:
                _coordinator.SetTool(ToolType.Axes);
                e.Handled = true;
                break;
            case Key.E:
                _coordinator.SetTool(ToolType.Eraser);
                e.Handled = true;
                break;
            case Key.B:
                if (shift)
                    _coordinator.CycleSheetLayout();
                else
                    _coordinator.CycleBackground();
                e.Handled = true;
                break;
            case Key.G:
                _coordinator.ToggleSnap();
                e.Handled = true;
                break;
            case Key.D:
                _coordinator.ToggleDashed();
                e.Handled = true;
                break;
            case Key.PageDown:
                _coordinator.NextPage();
                e.Handled = true;
                break;
            case Key.PageUp:
                _coordinator.PreviousPage();
                e.Handled = true;
                break;
            case Key.T:
                _coordinator.ToggleTimer();
                e.Handled = true;
                break;
            case Key.C or Key.Delete:
                _coordinator.Document.ClearUndoable();
                e.Handled = true;
                break;
            case Key.M:
                _coordinator.ToggleClickThrough();
                e.Handled = true;
                break;
            case Key.S:
                _coordinator.TakeSnapshot(_monitor);
                e.Handled = true;
                break;
        }
    }

    private void UpdateLivePreview(StrokePoint currentPhysical)
    {
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        var tool = _coordinator.ActiveTool;

        if (tool == ToolType.Laser)
        {
            var laser = new LaserStroke(
                Guid.NewGuid(),
                _coordinator.LaserColor,
                _coordinator.PenThickness + 1.5,
                [.. _activePoints],
                DateTimeOffset.UtcNow);
            CanvasHost.SetPreview(null, laser);
            return;
        }

        if (tool is ToolType.Pen or ToolType.Highlighter)
        {
            var pts = shift && _activePoints.Count >= 2
                ? (IReadOnlyList<StrokePoint>)[_activePoints[0], StrokeSmoother.ConstrainShapeEnd(_activePoints[0], currentPhysical, tool, true)]
                : [.. _activePoints];

            var isHi = tool == ToolType.Highlighter;
            var previewStroke = new StrokeElement(
                Guid.NewGuid(),
                _coordinator.ActiveColor,
                isHi ? _coordinator.HighlighterThickness : _coordinator.PenThickness,
                isHi ? _coordinator.Settings.HighlighterOpacity : 1.0,
                pts,
                isHi,
                _coordinator.Settings.UseStylusPressure);
            CanvasHost.SetPreview(previewStroke);
            return;
        }

        if (tool is ToolType.Line or ToolType.Arrow or ToolType.Rectangle or ToolType.Ellipse)
        {
            ResolveShape(currentPhysical, out var start, out var end);
            var previewShape = new ShapeElement(
                Guid.NewGuid(),
                _coordinator.ActiveColor,
                _coordinator.PenThickness,
                1.0,
                tool,
                start,
                end,
                Dashed: _coordinator.DashedLines);
            CanvasHost.SetPreview(previewShape);
            UpdateShapeMeasurement(currentPhysical, tool, start, end);
            return;
        }

        if (tool == ToolType.Axes)
        {
            var (hw, hh) = ComputeAxesExtents(currentPhysical, shift);
            var previewAxes = new AxesElement(
                Guid.NewGuid(),
                _coordinator.ActiveColor,
                Math.Clamp(_coordinator.PenThickness * 0.5, 1.5, 3.0),
                1.0,
                _shapeStart,
                hw,
                hh,
                CellPx);
            CanvasHost.SetPreview(previewAxes);
        }
    }

    private void CommitDrawing(StrokePoint endPhysical)
    {
        var tool = _coordinator.ActiveTool;
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        CanvasHost.SetPreview(null, null);
        CanvasHost.SetMeasureLabel(null, null);

        if (tool == ToolType.Eraser)
            return;

        if (tool == ToolType.Laser)
        {
            if (_activePoints.Count >= 2)
            {
                _coordinator.AddLaserStroke(new LaserStroke(
                    Guid.NewGuid(),
                    _coordinator.LaserColor,
                    _coordinator.PenThickness + 1.5,
                    [.. _activePoints],
                    DateTimeOffset.UtcNow));
            }
            _activePoints.Clear();
            return;
        }

        if (tool is ToolType.Pen or ToolType.Highlighter)
        {
            var isHi = tool == ToolType.Highlighter;
            IReadOnlyList<StrokePoint> finalPoints = shift && _activePoints.Count >= 2
                ? [_activePoints[0], StrokeSmoother.ConstrainShapeEnd(_activePoints[0], endPhysical, tool, true)]
                : StrokeSmoother.FilterPoints(_activePoints, 1.5);

            if (finalPoints.Count > 0)
            {
                _coordinator.Document.AddElement(new StrokeElement(
                    Guid.NewGuid(),
                    _coordinator.ActiveColor,
                    isHi ? _coordinator.HighlighterThickness : _coordinator.PenThickness,
                    isHi ? _coordinator.Settings.HighlighterOpacity : 1.0,
                    finalPoints,
                    isHi,
                    _coordinator.Settings.UseStylusPressure));
            }
            _activePoints.Clear();
            return;
        }

        if (tool is ToolType.Line or ToolType.Arrow or ToolType.Rectangle or ToolType.Ellipse)
        {
            ResolveShape(endPhysical, out var start, out var end);
            if (start.DistanceTo(end) >= 3.0)
            {
                _coordinator.Document.AddElement(new ShapeElement(
                    Guid.NewGuid(),
                    _coordinator.ActiveColor,
                    _coordinator.PenThickness,
                    1.0,
                    tool,
                    start,
                    end,
                    Dashed: _coordinator.DashedLines));
            }
            return;
        }

        if (tool == ToolType.Axes)
        {
            var snapped = MaybeSnap(endPhysical);
            var rawMax = Math.Max(Math.Abs(snapped.X - _shapeStart.X), Math.Abs(snapped.Y - _shapeStart.Y));
            if (rawMax >= CellPx)
            {
                var (hw, hh) = ComputeAxesExtents(endPhysical, shift);
                _coordinator.Document.AddElement(new AxesElement(
                    Guid.NewGuid(),
                    _coordinator.ActiveColor,
                    Math.Clamp(_coordinator.PenThickness * 0.5, 1.5, 3.0),
                    1.0,
                    _shapeStart,
                    hw,
                    hh,
                    CellPx));
            }
        }
    }

    public void CancelPolygon()
    {
        if (_polygonVertices.Count == 0)
            return;

        _polygonVertices.Clear();
        CanvasHost.SetPreview(null, null);
        CanvasHost.SetMeasureLabel(null, null);
    }

    private void UndoPolygonVertex()
    {
        if (_polygonVertices.Count == 0)
            return;

        _polygonVertices.RemoveAt(_polygonVertices.Count - 1);
        if (_polygonVertices.Count == 0)
        {
            CanvasHost.SetPreview(null, null);
            CanvasHost.SetMeasureLabel(null, null);
        }
        else
        {
            UpdatePolygonPreview(_polygonVertices[^1]);
        }
    }

    private void UpdatePolygonPreview(StrokePoint cursorPhysical)
    {
        if (_polygonVertices.Count == 0)
            return;

        var cursorTarget = MaybeSnap(cursorPhysical);
        var pts = new List<StrokePoint>(_polygonVertices) { cursorTarget };
        var preview = new PolygonElement(
            Guid.NewGuid(),
            _coordinator.ActiveColor,
            _coordinator.PenThickness,
            1.0,
            pts,
            Closed: false,
            Dashed: _coordinator.DashedLines);
        CanvasHost.SetPreview(preview);

        if (_coordinator.Settings.ShowMeasurements)
        {
            var (len, angle) = GridMath.Measure(_polygonVertices[^1], cursorTarget, CellPx);
            var label = LocalizationService.Format("MeasureLineHud", _coordinator.Settings.Language, len, angle);
            var dipPt = CoordinateTransform.PhysicalToMonitorDip(cursorPhysical.X, cursorPhysical.Y, _monitor);
            CanvasHost.SetMeasureLabel(new Point(dipPt.X, dipPt.Y), label);
        }
    }

    private void FinishPolygon(bool closed)
    {
        if (_polygonVertices.Count >= 2)
        {
            _coordinator.Document.AddElement(new PolygonElement(
                Guid.NewGuid(),
                _coordinator.ActiveColor,
                _coordinator.PenThickness,
                1.0,
                [.. _polygonVertices],
                closed && _polygonVertices.Count >= 3,
                Dashed: _coordinator.DashedLines));
        }

        _polygonVertices.Clear();
        CanvasHost.SetPreview(null, null);
        CanvasHost.SetMeasureLabel(null, null);
    }

    private bool SnapActive =>
        _coordinator.Settings.SnapToGrid && _coordinator.Settings.Background != BackgroundMode.None;

    private double CellPx =>
        GridMath.CellPx(_coordinator.Settings.GridCellDip, _monitor.DpiScaleX);

    private StrokePoint MaybeSnap(StrokePoint p) =>
        SnapActive ? GridMath.SnapToGrid(p, _monitor, _coordinator.Settings.GridCellDip) : p;

    private void ResolveShape(StrokePoint rawEnd, out StrokePoint start, out StrokePoint end)
    {
        var tool = _coordinator.ActiveTool;
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);

        end = StrokeSmoother.ConstrainShapeEnd(_shapeStart, rawEnd, tool, shift);
        end = MaybeSnap(end);
        start = _shapeStart;

        if (ctrl && tool is ToolType.Rectangle or ToolType.Ellipse)
        {
            start = new StrokePoint(2 * _shapeStart.X - end.X, 2 * _shapeStart.Y - end.Y, _shapeStart.Pressure);
        }
    }

    private (double HalfWidth, double HalfHeight) ComputeAxesExtents(StrokePoint rawEnd, bool shift)
    {
        var end = MaybeSnap(rawEnd);
        var hw = Math.Abs(end.X - _shapeStart.X);
        var hh = Math.Abs(end.Y - _shapeStart.Y);
        var cell = CellPx;

        if (shift || hh < cell)
            hh = hw;
        if (hw < cell)
            hw = hh;

        hw = Math.Max(hw, 2.0 * cell);
        hh = Math.Max(hh, 2.0 * cell);
        return (hw, hh);
    }

    private void UpdateShapeMeasurement(StrokePoint cursorPhysical, ToolType tool, StrokePoint start, StrokePoint end)
    {
        if (!_coordinator.Settings.ShowMeasurements)
            return;

        string text;
        if (tool is ToolType.Line or ToolType.Arrow)
        {
            var (len, angle) = GridMath.Measure(start, end, CellPx);
            text = LocalizationService.Format("MeasureLineHud", _coordinator.Settings.Language, len, angle);
        }
        else
        {
            var wCells = Math.Abs(end.X - start.X) / CellPx;
            var hCells = Math.Abs(end.Y - start.Y) / CellPx;
            text = LocalizationService.Format("MeasureBoxHud", _coordinator.Settings.Language, wCells, hCells);
        }

        var dipPt = CoordinateTransform.PhysicalToMonitorDip(cursorPhysical.X, cursorPhysical.Y, _monitor);
        CanvasHost.SetMeasureLabel(new Point(dipPt.X, dipPt.Y), text);
    }

    private void EraseAt(StrokePoint physical)
    {
        var elements = _coordinator.Document.Elements;
        for (var i = elements.Count - 1; i >= 0; i--)
        {
            if (HitTester.HitTest(elements[i], physical.X, physical.Y, tolerance: 12.0))
            {
                _coordinator.Document.RemoveElement(elements[i]);
                break;
            }
        }
    }

    private void OpenTextBox(Point dip, StrokePoint physical)
    {
        _textOriginPhysical = physical;
        var fontSize = Math.Clamp(16.0 + _coordinator.PenThickness * 1.4, 16.0, 42.0);
        var c = _coordinator.ActiveColor;

        var box = new TextBox
        {
            MinWidth = 140,
            MaxWidth = 600,
            AcceptsReturn = true,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = fontSize,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B)),
            Background = new SolidColorBrush(Color.FromArgb(225, 24, 24, 27)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(180, c.R, c.G, c.B)),
            BorderThickness = new Thickness(1.5),
            Padding = new Thickness(8, 4, 8, 4),
            CaretBrush = Brushes.White
        };

        box.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                DismissTextBox(commit: true);
                args.Handled = true;
            }
            else if (args.Key == Key.Escape)
            {
                DismissTextBox(commit: false);
                args.Handled = true;
            }
        };

        Canvas.SetLeft(box, dip.X);
        Canvas.SetTop(box, dip.Y);
        EditorLayer.Children.Add(box);
        _activeTextBox = box;
        box.Focus();
        ShowHud(LocalizationService.Get("TextHint", _coordinator.Settings.Language));
    }

    private void DismissTextBox(bool commit)
    {
        if (_activeTextBox is null)
            return;

        var box = _activeTextBox;
        _activeTextBox = null;
        EditorLayer.Children.Remove(box);

        if (commit && !string.IsNullOrWhiteSpace(box.Text))
        {
            _coordinator.Document.AddElement(new TextElement(
                Guid.NewGuid(),
                _coordinator.ActiveColor,
                box.FontSize,
                box.Text.TrimEnd(),
                _textOriginPhysical.X,
                _textOriginPhysical.Y));
        }

        Focus();
    }

    private void CancelActiveInput()
    {
        _isDrawing = false;
        _activePoints.Clear();
        if (IsMouseCaptured)
            ReleaseMouseCapture();
        CanvasHost.SetPreview(null, null);
        CanvasHost.SetMeasureLabel(null, null);
    }

    private float ReadStylusPressure(MouseEventArgs e)
    {
        if (!_coordinator.Settings.UseStylusPressure || e.StylusDevice is null)
            return 0.5f;

        var pts = e.StylusDevice.GetStylusPoints(RootGrid);
        return pts.Count > 0 ? pts[^1].PressureFactor : 0.5f;
    }

    private static bool IsDescendantOf(DependencyObject child, DependencyObject parent)
    {
        var current = child;
        while (current is not null)
        {
            if (ReferenceEquals(current, parent))
                return true;
            current = VisualTreeHelper.GetParent(current);
        }
        return false;
    }
}
