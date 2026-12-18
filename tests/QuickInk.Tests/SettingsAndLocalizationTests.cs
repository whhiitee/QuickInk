using QuickInk.Core.Models;
using QuickInk.Core.Services;

namespace QuickInk.Tests;

public sealed class SettingsAndLocalizationTests
{
    [Fact]
    public void SettingsStore_RoundTripAndCorruptFallback()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "QuickInkTests_" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(tempDir, "settings.json");

        try
        {
            var store = new SettingsStore(path);
            var original = new AppSettings
            {
                ToggleHotkey = "Ctrl+Shift+D",
                ClearOnSecondHotkeyPress = false,
                HideToolbarOnStart = true,
                DefaultThickness = 9.5,
                Language = "ru",
                Background = BackgroundMode.Notebook,
                SheetLayout = SheetLayout.RightHalf,
                ExamDurationMinutes = 180,
                GridCellDip = 30.0,
                SnapToGrid = false,
                ShowMeasurements = false
            };

            store.Save(original);
            var loaded = store.Load();

            Assert.Equal("Ctrl+Shift+D", loaded.ToggleHotkey);
            Assert.False(loaded.ClearOnSecondHotkeyPress);
            Assert.True(loaded.HideToolbarOnStart);
            Assert.Equal(9.5, loaded.DefaultThickness);
            Assert.Equal("ru", loaded.Language);
            Assert.Equal(BackgroundMode.Notebook, loaded.Background);
            Assert.Equal(SheetLayout.RightHalf, loaded.SheetLayout);
            Assert.Equal(180, loaded.ExamDurationMinutes);
            Assert.Equal(30.0, loaded.GridCellDip);
            Assert.False(loaded.SnapToGrid);
            Assert.False(loaded.ShowMeasurements);

            var cloned = loaded.Clone();
            Assert.Equal(loaded.Background, cloned.Background);
            Assert.Equal(loaded.SheetLayout, cloned.SheetLayout);
            Assert.Equal(loaded.ExamDurationMinutes, cloned.ExamDurationMinutes);
            Assert.Equal(loaded.GridCellDip, cloned.GridCellDip);
            Assert.Equal(loaded.SnapToGrid, cloned.SnapToGrid);
            Assert.Equal(loaded.ShowMeasurements, cloned.ShowMeasurements);

            // Normalize clamps out-of-range exam settings
            cloned.GridCellDip = 500.0;
            cloned.ExamDurationMinutes = -3;
            cloned.Normalize();
            Assert.Equal(64.0, cloned.GridCellDip);
            Assert.Equal(0, cloned.ExamDurationMinutes);

            // Corrupt JSON should safely fall back to defaults without throwing
            File.WriteAllText(path, "{ broken json !!!");
            var fallback = store.Load();
            Assert.Equal("F9", fallback.ToggleHotkey);
            Assert.True(fallback.ClearOnSecondHotkeyPress);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void Localization_EnglishAndRussianHaveExactKeyParity()
    {
        var enKeys = LocalizationService.English.Keys.OrderBy(k => k).ToArray();
        var ruKeys = LocalizationService.Russian.Keys.OrderBy(k => k).ToArray();

        Assert.Equal(enKeys, ruKeys);
        Assert.Equal("ru", LocalizationService.ResolveLanguage("auto", "ru"));
        Assert.Equal("en", LocalizationService.ResolveLanguage("auto", "de"));
        Assert.Equal("en", LocalizationService.ResolveLanguage("en", "ru"));
    }
}
