using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using QuickInk.Core.Models;
using QuickInk.Core.Services;

namespace QuickInk.App.Views;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _workingCopy;
    private readonly Action _pauseGlobalHotkey;
    private readonly Action _resumeGlobalHotkey;
    private bool _isInitializing = true;

    public AppSettings ResultSettings => _workingCopy;

    public SettingsWindow(AppSettings currentSettings, Action pauseGlobalHotkey, Action resumeGlobalHotkey)
    {
        _workingCopy = currentSettings.Clone();
        _pauseGlobalHotkey = pauseGlobalHotkey;
        _resumeGlobalHotkey = resumeGlobalHotkey;

        InitializeComponent();
        PopulateControls();
        ApplyLocalization(_workingCopy.Language);
        _isInitializing = false;

        Closed += (_, _) => _resumeGlobalHotkey();
    }

    private void PopulateControls()
    {
        HotkeyBox.Text = _workingCopy.ToggleHotkey;
        RadioClearOnSecond.IsChecked = _workingCopy.ClearOnSecondHotkeyPress;
        RadioKeepOnSecond.IsChecked = !_workingCopy.ClearOnSecondHotkeyPress;
        CheckHideToolbar.IsChecked = _workingCopy.HideToolbarOnStart;
        CheckPressure.IsChecked = _workingCopy.UseStylusPressure;
        CheckSaveSnapshots.IsChecked = _workingCopy.SaveSnapshotsToPictures;
        CheckStartup.IsChecked = _workingCopy.LaunchAtStartup;
        ThicknessSlider.Value = _workingCopy.DefaultThickness;
        ThicknessValueText.Text = $"{(int)_workingCopy.DefaultThickness} px";
        GridCellSlider.Value = _workingCopy.GridCellDip;
        GridCellValueText.Text = $"{(int)_workingCopy.GridCellDip} px";
        CheckShowMeasurements.IsChecked = _workingCopy.ShowMeasurements;

        LanguageCombo.ItemsSource = new[]
        {
            new KeyValuePair<string, string>("auto", LocalizationService.Get("LangAuto", _workingCopy.Language)),
            new KeyValuePair<string, string>("en", LocalizationService.Get("LangEn", _workingCopy.Language)),
            new KeyValuePair<string, string>("ru", LocalizationService.Get("LangRu", _workingCopy.Language))
        };
        LanguageCombo.DisplayMemberPath = "Value";
        LanguageCombo.SelectedValuePath = "Key";
        LanguageCombo.SelectedValue = _workingCopy.Language;

        PopulateExamDurationCombo(_workingCopy.Language, _workingCopy.ExamDurationMinutes);
    }

    private void PopulateExamDurationCombo(string lang, int selectedMinutes)
    {
        var items = new List<KeyValuePair<int, string>>
        {
            new(0, LocalizationService.Get("ExamStopwatch", lang)),
            new(235, LocalizationService.Get("Exam235", lang)),
            new(210, LocalizationService.Get("Exam210", lang)),
            new(180, LocalizationService.Get("Exam180", lang))
        };

        if (items.All(i => i.Key != selectedMinutes))
            items.Add(new KeyValuePair<int, string>(selectedMinutes, LocalizationService.Format("ExamCustom", lang, selectedMinutes)));

        ExamDurationCombo.ItemsSource = items;
        ExamDurationCombo.DisplayMemberPath = "Value";
        ExamDurationCombo.SelectedValuePath = "Key";
        ExamDurationCombo.SelectedValue = selectedMinutes;
    }

    private void ApplyLocalization(string lang)
    {
        Title = LocalizationService.Get("SettingsTitle", lang);
        HeaderTitle.Text = LocalizationService.Get("SettingsTitle", lang);
        HeaderSubtitle.Text = LocalizationService.Get("SettingsSubtitle", lang);
        HotkeyLabel.Text = LocalizationService.Get("SettingsHotkeyLabel", lang);
        HotkeyHint.Text = LocalizationService.Get("SettingsHotkeyHint", lang);
        BehaviorHeader.Text = LocalizationService.Get("SettingsBehaviorHeader", lang);
        RadioClearOnSecond.Content = LocalizationService.Get("SettingsClearOnSecondPress", lang);
        RadioKeepOnSecond.Content = LocalizationService.Get("SettingsKeepOnSecondPress", lang);
        CheckHideToolbar.Content = LocalizationService.Get("SettingsHideToolbar", lang);
        CheckPressure.Content = LocalizationService.Get("SettingsUsePressure", lang);
        CheckSaveSnapshots.Content = LocalizationService.Get("SettingsSaveSnapshots", lang);
        CheckStartup.Content = LocalizationService.Get("SettingsStartup", lang);
        ThicknessLabel.Text = LocalizationService.Get("SettingsThicknessLabel", lang);
        LanguageLabel.Text = LocalizationService.Get("SettingsLanguageLabel", lang);
        ExamHeader.Text = LocalizationService.Get("SettingsExamHeader", lang);
        GridCellLabel.Text = LocalizationService.Get("SettingsGridCellLabel", lang);
        ExamDurationLabel.Text = LocalizationService.Get("SettingsExamDurationLabel", lang);
        CheckShowMeasurements.Content = LocalizationService.Get("SettingsShowMeasurements", lang);
        SaveBtn.Content = LocalizationService.Get("SettingsSave", lang);
        CancelBtn.Content = LocalizationService.Get("SettingsCancel", lang);
    }

    private void HotkeyBox_GotFocus(object sender, RoutedEventArgs e)
    {
        _pauseGlobalHotkey();
        HotkeyBox.BorderBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246));
        HotkeyBox.Text = LocalizationService.Get("SettingsPressKey", _workingCopy.Language);
    }

    private void HotkeyBox_LostFocus(object sender, RoutedEventArgs e)
    {
        HotkeyBox.BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70));
        HotkeyBox.Text = _workingCopy.ToggleHotkey;
        _resumeGlobalHotkey();
    }

    private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        // Ignore standalone modifier presses
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.DeadCharProcessed)
        {
            return;
        }

        if (key == Key.Escape)
        {
            HotkeyBox.Text = _workingCopy.ToggleHotkey;
            SaveBtn.Focus();
            return;
        }

        var vk = KeyInterop.VirtualKeyFromKey(key);
        var mods = HotkeyModifiers.None;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) mods |= HotkeyModifiers.Control;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) mods |= HotkeyModifiers.Alt;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) mods |= HotkeyModifiers.Shift;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) mods |= HotkeyModifiers.Win;

        var candidate = new HotkeyBinding(mods, vk);
        if (candidate.IsValid)
        {
            _workingCopy.ToggleHotkey = candidate.ToDisplayString();
            HotkeyBox.Text = _workingCopy.ToggleHotkey;
            SaveBtn.Focus();
        }
    }

    private void ResetHotkeyBtn_Click(object sender, RoutedEventArgs e)
    {
        _workingCopy.ToggleHotkey = HotkeyBinding.Default.ToDisplayString();
        HotkeyBox.Text = _workingCopy.ToggleHotkey;
    }

    private void ThicknessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (ThicknessValueText is not null)
            ThicknessValueText.Text = $"{(int)e.NewValue} px";
    }

    private void GridCellSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (GridCellValueText is not null)
            GridCellValueText.Text = $"{(int)e.NewValue} px";
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing)
            return;

        if (LanguageCombo.SelectedValue is string lang)
        {
            _workingCopy.Language = lang;
            var currentDuration = ExamDurationCombo.SelectedValue is int d ? d : _workingCopy.ExamDurationMinutes;
            ApplyLocalization(lang);
            PopulateExamDurationCombo(lang, currentDuration);
        }
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        _workingCopy.ClearOnSecondHotkeyPress = RadioClearOnSecond.IsChecked == true;
        _workingCopy.HideToolbarOnStart = CheckHideToolbar.IsChecked == true;
        _workingCopy.UseStylusPressure = CheckPressure.IsChecked == true;
        _workingCopy.SaveSnapshotsToPictures = CheckSaveSnapshots.IsChecked == true;
        _workingCopy.LaunchAtStartup = CheckStartup.IsChecked == true;
        _workingCopy.DefaultThickness = ThicknessSlider.Value;
        _workingCopy.GridCellDip = GridCellSlider.Value;
        _workingCopy.ShowMeasurements = CheckShowMeasurements.IsChecked == true;
        if (ExamDurationCombo.SelectedValue is int duration)
            _workingCopy.ExamDurationMinutes = duration;
        _workingCopy.Normalize();

        DialogResult = true;
        Close();
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
