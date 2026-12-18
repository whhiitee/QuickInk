using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using QuickInk.App.Interop;
using QuickInk.App.Overlay;
using QuickInk.Core.Models;
using QuickInk.Core.Services;

namespace QuickInk.App.Views;

public partial class FloatingToolbarWindow : Window
{
    private static readonly Brush ActiveToolBg = new SolidColorBrush(Color.FromArgb(255, 59, 130, 246));
    private static readonly Brush ActiveChipBg = new SolidColorBrush(Color.FromArgb(0x55, 0x3B, 0x82, 0xF6));
    private static readonly Brush TimerRunningBg = new SolidColorBrush(Color.FromArgb(0x33, 0x10, 0xB9, 0x81));
    private static readonly Brush TimerNormalFg = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD8));
    private static readonly Brush TimerWarnFg = new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24));
    private static readonly Brush TimerOverFg = new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71));
    private static readonly Brush InactiveToolBg = Brushes.Transparent;
    private static readonly Brush ActiveRingBrush = Brushes.White;
    private static readonly Brush InactiveRingBrush = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255));

    private readonly OverlayCoordinator _coordinator;
    private readonly SettingsStore _settingsStore;
    private readonly Dictionary<ToolType, Button> _toolButtons;
    private readonly List<Button> _swatchButtons = [];

    static FloatingToolbarWindow()
    {
        ActiveToolBg.Freeze();
        ActiveChipBg.Freeze();
        TimerRunningBg.Freeze();
        TimerNormalFg.Freeze();
        TimerWarnFg.Freeze();
        TimerOverFg.Freeze();
        InactiveRingBrush.Freeze();
    }

    public FloatingToolbarWindow(OverlayCoordinator coordinator, SettingsStore settingsStore)
    {
        _coordinator = coordinator;
        _settingsStore = settingsStore;
        InitializeComponent();

        _toolButtons = new Dictionary<ToolType, Button>
        {
            [ToolType.Pen] = BtnPen,
            [ToolType.Highlighter] = BtnHighlighter,
            [ToolType.Line] = BtnLine,
            [ToolType.Arrow] = BtnArrow,
            [ToolType.Rectangle] = BtnRect,
            [ToolType.Ellipse] = BtnEllipse,
            [ToolType.Polygon] = BtnPolygon,
            [ToolType.Axes] = BtnAxes,
            [ToolType.Laser] = BtnLaser,
            [ToolType.Text] = BtnText,
            [ToolType.Eraser] = BtnEraser
        };

        _coordinator.DocumentChanged += (_, _) => Dispatcher.Invoke(() => SyncState(_coordinator));
        SourceInitialized += OnSourceInitialized;
        BuildSwatches();
        ApplyLocalization(_coordinator.Settings.Language);
    }

    public void ShowAtSavedOrDefault(IReadOnlyList<OverlayWindow> overlays)
    {
        if (!IsVisible)
            Show();

        UpdateLayout();

        if (_coordinator.Settings.ToolbarX is { } sx && _coordinator.Settings.ToolbarY is { } sy)
        {
            Left = sx;
            Top = sy;
        }
        else
        {
            var primary = overlays.FirstOrDefault(o => o.Monitor.IsPrimary)?.Monitor
                ?? (overlays.Count > 0 ? overlays[0].Monitor : default);
            if (primary.WidthPx > 0)
            {
                var dpiScale = Math.Max(0.5, primary.DpiScaleX);
                var originDipX = primary.LeftPx / dpiScale;
                var originDipY = primary.TopPx / dpiScale;
                Left = originDipX + (primary.WidthDip - ActualWidth) * 0.5;
                Top = originDipY + primary.HeightDip - ActualHeight - 42;
            }
        }

        EnsureTopmostNoActivate();
    }

    public void SyncState(OverlayCoordinator coordinator)
    {
        foreach (var (tool, btn) in _toolButtons)
        {
            btn.Background = tool == coordinator.ActiveTool ? ActiveToolBg : InactiveToolBg;
        }

        for (var i = 0; i < _swatchButtons.Count; i++)
        {
            var isSelected = i == coordinator.Settings.SelectedColorIndex && coordinator.ActiveTool != ToolType.Eraser;
            _swatchButtons[i].BorderBrush = isSelected ? ActiveRingBrush : InactiveRingBrush;
            _swatchButtons[i].BorderThickness = new Thickness(isSelected ? 2.0 : 1.0);
        }

        var width = coordinator.ActiveTool == ToolType.Highlighter
            ? coordinator.HighlighterThickness
            : coordinator.PenThickness;
        ThicknessLabel.Text = $"{(int)Math.Round(width)}px";

        BtnUndo.IsEnabled = coordinator.Document.CanUndo;
        BtnRedo.IsEnabled = coordinator.Document.CanRedo;
        BtnClear.IsEnabled = coordinator.Document.HasAnnotations;
        BtnClickThrough.Background = coordinator.State == OverlayState.ClickThrough ? ActiveToolBg : InactiveToolBg;

        var lang = coordinator.Settings.Language;
        var bg = coordinator.Settings.Background;
        BackgroundLabel.Text = LocalizationService.Get($"Bg{bg}", lang);
        BtnBackground.Background = bg != BackgroundMode.None ? ActiveChipBg : InactiveToolBg;

        var canHalf = bg is BackgroundMode.Notebook or BackgroundMode.Board;
        BtnLayout.IsEnabled = canHalf;
        LayoutLabel.Text = LocalizationService.Get($"Layout{coordinator.Settings.SheetLayout}", lang);

        BtnSnap.Background = coordinator.Settings.SnapToGrid ? ActiveChipBg : InactiveToolBg;
        BtnDashed.Background = coordinator.DashedLines ? ActiveChipBg : InactiveToolBg;

        PageLabel.Text = $"{coordinator.Session.CurrentIndex + 1}/{coordinator.Session.Pages.Count}";
        BtnPrevPage.IsEnabled = coordinator.Session.CurrentIndex > 0;

        UpdateTimer(coordinator);
    }

    public void UpdateTimer(OverlayCoordinator coordinator)
    {
        var d = coordinator.Settings.ExamDurationMinutes;
        var t = coordinator.Timer.GetDisplayTime(d);
        TimerLabel.Text = ExamTimer.FormatClock(t);
        TimerLabel.Foreground = d > 0 && t <= TimeSpan.Zero
            ? TimerOverFg
            : d > 0 && t <= TimeSpan.FromMinutes(30)
                ? TimerWarnFg
                : TimerNormalFg;
        BtnTimer.Background = coordinator.Timer.IsRunning ? TimerRunningBg : InactiveToolBg;
    }

    public void ApplyLocalization(string language)
    {
        BtnPen.ToolTip = LocalizationService.Get("ToolPen", language);
        BtnHighlighter.ToolTip = LocalizationService.Get("ToolHighlighter", language);
        BtnLine.ToolTip = LocalizationService.Get("ToolLine", language);
        BtnArrow.ToolTip = LocalizationService.Get("ToolArrow", language);
        BtnRect.ToolTip = LocalizationService.Get("ToolRectangle", language);
        BtnEllipse.ToolTip = LocalizationService.Get("ToolEllipse", language);
        BtnPolygon.ToolTip = LocalizationService.Get("ToolPolygon", language);
        BtnAxes.ToolTip = LocalizationService.Get("ToolAxes", language);
        BtnLaser.ToolTip = LocalizationService.Get("ToolLaser", language);
        BtnText.ToolTip = LocalizationService.Get("ToolText", language);
        BtnEraser.ToolTip = LocalizationService.Get("ToolEraser", language);
        BtnUndo.ToolTip = LocalizationService.Get("ActionUndo", language);
        BtnRedo.ToolTip = LocalizationService.Get("ActionRedo", language);
        BtnClear.ToolTip = LocalizationService.Get("ActionClear", language);
        BtnClickThrough.ToolTip = LocalizationService.Get("ActionClickThrough", language);
        BtnSnapshot.ToolTip = LocalizationService.Get("ActionSnapshot", language);
        BtnSettings.ToolTip = LocalizationService.Get("ActionSettings", language);
        BtnClose.ToolTip = LocalizationService.Get("ActionExitDraw", language);

        BtnBackground.ToolTip = LocalizationService.Get("ActionBackground", language);
        BtnLayout.ToolTip = LocalizationService.Get("ActionLayout", language);
        BtnSnap.ToolTip = LocalizationService.Get("ActionSnap", language);
        BtnDashed.ToolTip = LocalizationService.Get("ActionDashed", language);
        BtnPrevPage.ToolTip = LocalizationService.Get("ActionPrevPage", language);
        BtnNextPage.ToolTip = LocalizationService.Get("ActionNextPage", language);
        BtnTimer.ToolTip = LocalizationService.Get("ActionTimer", language);

        SnapLabel.Text = LocalizationService.Get("ChipSnap", language);
        DashedLabel.Text = LocalizationService.Get("ChipDashed", language);
        SyncState(_coordinator);
    }

    private void BuildSwatches()
    {
        SwatchPanel.Children.Clear();
        _swatchButtons.Clear();

        var style = (Style)FindResource("SwatchBtnStyle");
        var palette = _coordinator.Settings.ColorPalette;

        for (var i = 0; i < palette.Count; i++)
        {
            var idx = i;
            var ac = AnnotationColor.FromHexOrDefault(palette[i], AnnotationColor.Red);
            var brush = new SolidColorBrush(Color.FromArgb(ac.A, ac.R, ac.G, ac.B));
            brush.Freeze();

            var btn = new Button
            {
                Style = style,
                Background = brush,
                BorderBrush = InactiveRingBrush,
                BorderThickness = new Thickness(1)
            };
            btn.Click += (_, _) => _coordinator.SetColorIndex(idx);
            _swatchButtons.Add(btn);
            SwatchPanel.Children.Add(btn);
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new nint(exStyle));
    }

    private void EnsureTopmostNoActivate()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != nint.Zero)
        {
            NativeMethods.SetWindowPos(
                hwnd,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }
    }

    private void DragHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
            _coordinator.Settings.ToolbarX = Left;
            _coordinator.Settings.ToolbarY = Top;
            _settingsStore.Save(_coordinator.Settings);
        }
    }

    private void ToolButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && Enum.TryParse<ToolType>(tag, out var tool))
            _coordinator.SetTool(tool);
    }

    private void Undo_Click(object sender, RoutedEventArgs e) => _coordinator.Document.Undo();
    private void Redo_Click(object sender, RoutedEventArgs e) => _coordinator.Document.Redo();
    private void Clear_Click(object sender, RoutedEventArgs e) => _coordinator.Document.ClearUndoable();
    private void ClickThrough_Click(object sender, RoutedEventArgs e) => _coordinator.ToggleClickThrough();
    private void Snapshot_Click(object sender, RoutedEventArgs e) => _coordinator.TakeSnapshot();
    private void Settings_Click(object sender, RoutedEventArgs e) => _coordinator.RequestOpenSettings();
    private void Close_Click(object sender, RoutedEventArgs e) => _coordinator.ClearAndHide();

    private void Background_Click(object sender, RoutedEventArgs e) => _coordinator.CycleBackground();

    private void Background_RightClick(object sender, MouseButtonEventArgs e)
    {
        _coordinator.CycleSheetLayout();
        e.Handled = true;
    }

    private void Layout_Click(object sender, RoutedEventArgs e) => _coordinator.CycleSheetLayout();
    private void Snap_Click(object sender, RoutedEventArgs e) => _coordinator.ToggleSnap();
    private void Dashed_Click(object sender, RoutedEventArgs e) => _coordinator.ToggleDashed();
    private void PrevPage_Click(object sender, RoutedEventArgs e) => _coordinator.PreviousPage();
    private void NextPage_Click(object sender, RoutedEventArgs e) => _coordinator.NextPage();
    private void Timer_Click(object sender, RoutedEventArgs e) => _coordinator.ToggleTimer();

    private void Timer_RightClick(object sender, MouseButtonEventArgs e)
    {
        _coordinator.ResetTimer();
        e.Handled = true;
    }
}
