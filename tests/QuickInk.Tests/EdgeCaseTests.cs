using QuickInk.Core.Geometry;
using QuickInk.Core.Models;

namespace QuickInk.Tests;

public sealed class EdgeCaseTests
{
    [Fact]
    public void AnnotationColor_HexParsingAndNormalization_HandlesValidAndInvalidInputs()
    {
        Assert.True(AnnotationColor.TryFromHex("#3B82F6", out var blue));
        Assert.Equal(255, blue.A);
        Assert.Equal(0x3B, blue.R);
        Assert.Equal(0x82, blue.G);
        Assert.Equal(0xF6, blue.B);
        Assert.Equal("#FF3B82F6", blue.ToHex());

        Assert.True(AnnotationColor.TryFromHex("80EF4444", out var semiRed));
        Assert.Equal(0x80, semiRed.A);

        Assert.False(AnnotationColor.TryFromHex("#123", out _));
        Assert.Equal(AnnotationColor.White, AnnotationColor.FromHexOrDefault("bad", AnnotationColor.White));
    }

    [Fact]
    public void AppSettings_Normalize_ClampsOutOfRangeValues()
    {
        var settings = new AppSettings
        {
            ToggleHotkey = "InvalidKeyName",
            DefaultThickness = -10,
            HighlighterThickness = 500,
            HighlighterOpacity = 2.5,
            LaserFadeMs = 10,
            LaserColorHex = "not-a-color",
            SelectedColorIndex = 99,
            Language = "fr",
            ColorPalette = []
        };

        settings.Normalize();

        Assert.Equal("F9", settings.ToggleHotkey);
        Assert.Equal(1.0, settings.DefaultThickness);
        Assert.Equal(72.0, settings.HighlighterThickness);
        Assert.Equal(0.9, settings.HighlighterOpacity);
        Assert.Equal(300, settings.LaserFadeMs);
        Assert.Equal(AnnotationColor.LaserPink.ToHex(), settings.LaserColorHex);
        Assert.Equal(6, settings.ColorPalette.Count);
        Assert.Equal(0, settings.SelectedColorIndex);
        Assert.Equal("auto", settings.Language);
    }

    [Fact]
    public void CoordinateTransform_NegativeLeftMonitor_ConvertsCorrectly()
    {
        // Secondary monitor placed to the LEFT of primary at (-2560, -200) @ 125% DPI
        var leftMonitor = new MonitorBounds("DISPLAY_LEFT", -2560, -200, 2560, 1440, 1.25, 1.25, false);

        var dip = CoordinateTransform.PhysicalToMonitorDip(-2560 + 250, -200 + 125, leftMonitor);
        Assert.Equal(200.0, dip.X, 4);
        Assert.Equal(100.0, dip.Y, 4);

        var physical = CoordinateTransform.MonitorDipToPhysical(dip.X, dip.Y, leftMonitor);
        Assert.Equal(-2310.0, physical.X, 4);
        Assert.Equal(-75.0, physical.Y, 4);
    }

    [Fact]
    public void HitTester_ArrowAndSinglePointStroke_WorkAsExpected()
    {
        var arrow = new ShapeElement(
            Guid.NewGuid(), AnnotationColor.Red, 4.0, 1.0,
            ToolType.Arrow, new(0, 0), new(100, 100));
        Assert.True(HitTester.HitTest(arrow, 50, 52));
        Assert.False(HitTester.HitTest(arrow, 50, 10));

        var dot = new StrokeElement(
            Guid.NewGuid(), AnnotationColor.White, 6.0, 1.0,
            [new(200, 200)], false, false);
        Assert.True(HitTester.HitTest(dot, 204, 204));
        Assert.False(HitTester.HitTest(dot, 240, 240));
    }
}
