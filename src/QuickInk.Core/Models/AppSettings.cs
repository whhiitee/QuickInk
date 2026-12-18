namespace QuickInk.Core.Models;

/// <summary>
/// Persisted application configuration.
/// </summary>
public sealed class AppSettings
{
    public string ToggleHotkey { get; set; } = "F9";

    /// <summary>
    /// When true (default), pressing the global hotkey a second time clears all annotations and exits drawing mode.
    /// When false, annotations remain preserved when hiding and reappear on the next toggle.
    /// </summary>
    public bool ClearOnSecondHotkeyPress { get; set; } = true;

    /// <summary>
    /// When true, the floating toolbar stays hidden during drawing for pure hotkey-driven annotation.
    /// </summary>
    public bool HideToolbarOnStart { get; set; } = false;

    public double? ToolbarX { get; set; }
    public double? ToolbarY { get; set; }

    public ToolType DefaultTool { get; set; } = ToolType.Pen;
    public int SelectedColorIndex { get; set; } = 0;
    public double DefaultThickness { get; set; } = 4.0;
    public double HighlighterThickness { get; set; } = 20.0;
    public double HighlighterOpacity { get; set; } = 0.38;
    public string LaserColorHex { get; set; } = "#FFFF2E55";
    public int LaserFadeMs { get; set; } = 1200;
    public bool UseStylusPressure { get; set; } = true;
    public bool SaveSnapshotsToPictures { get; set; } = true;
    public bool LaunchAtStartup { get; set; } = false;
    public string Language { get; set; } = "auto";
    public BackgroundMode Background { get; set; } = BackgroundMode.None;
    public SheetLayout SheetLayout { get; set; } = SheetLayout.Full;
    public double GridCellDip { get; set; } = 24.0;
    public bool SnapToGrid { get; set; } = true;
    public bool ShowMeasurements { get; set; } = true;
    public int ExamDurationMinutes { get; set; } = 235;

    public List<string> ColorPalette { get; set; } =
    [
        "#FFEF4444", // Red
        "#FFF59E0B", // Amber
        "#FF10B981", // Emerald
        "#FF3B82F6", // Sky Blue
        "#FF8B5CF6", // Violet
        "#FFFFFFFF", // White
        "#FF111827"  // Near-black (for light notebook paper)
    ];

    public AppSettings Clone() => new()
    {
        ToggleHotkey = ToggleHotkey,
        ClearOnSecondHotkeyPress = ClearOnSecondHotkeyPress,
        HideToolbarOnStart = HideToolbarOnStart,
        ToolbarX = ToolbarX,
        ToolbarY = ToolbarY,
        DefaultTool = DefaultTool,
        SelectedColorIndex = SelectedColorIndex,
        DefaultThickness = DefaultThickness,
        HighlighterThickness = HighlighterThickness,
        HighlighterOpacity = HighlighterOpacity,
        LaserColorHex = LaserColorHex,
        LaserFadeMs = LaserFadeMs,
        UseStylusPressure = UseStylusPressure,
        SaveSnapshotsToPictures = SaveSnapshotsToPictures,
        LaunchAtStartup = LaunchAtStartup,
        Language = Language,
        Background = Background,
        SheetLayout = SheetLayout,
        GridCellDip = GridCellDip,
        SnapToGrid = SnapToGrid,
        ShowMeasurements = ShowMeasurements,
        ExamDurationMinutes = ExamDurationMinutes,
        ColorPalette = [.. ColorPalette]
    };

    public void Normalize()
    {
        if (!HotkeyBinding.TryParse(ToggleHotkey, out _))
            ToggleHotkey = HotkeyBinding.Default.ToDisplayString();

        DefaultThickness = Math.Clamp(DefaultThickness, 1.0, 48.0);
        HighlighterThickness = Math.Clamp(HighlighterThickness, 4.0, 72.0);
        HighlighterOpacity = Math.Clamp(HighlighterOpacity, 0.1, 0.9);
        LaserFadeMs = Math.Clamp(LaserFadeMs, 300, 5000);
        GridCellDip = Math.Clamp(GridCellDip, 12.0, 64.0);
        ExamDurationMinutes = Math.Clamp(ExamDurationMinutes, 0, 600);

        if (!Enum.IsDefined(Background))
            Background = BackgroundMode.None;
        if (!Enum.IsDefined(SheetLayout))
            SheetLayout = SheetLayout.Full;

        if (!AnnotationColor.TryFromHex(LaserColorHex, out _))
            LaserColorHex = AnnotationColor.LaserPink.ToHex();

        if (ColorPalette is null || ColorPalette.Count == 0)
        {
            ColorPalette =
            [
                "#FFEF4444",
                "#FFF59E0B",
                "#FF10B981",
                "#FF3B82F6",
                "#FF8B5CF6",
                "#FFFFFFFF",
                "#FF111827"
            ];
        }

        if (SelectedColorIndex < 0 || SelectedColorIndex >= ColorPalette.Count)
            SelectedColorIndex = 0;

        if (Language is not ("auto" or "en" or "ru"))
            Language = "auto";
    }
}
