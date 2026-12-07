using System.Windows;
using QuickInk.App.Interop;
using QuickInk.App.Overlay;
using QuickInk.App.Tray;
using QuickInk.App.Views;
using QuickInk.Core.Models;
using QuickInk.Core.Services;

namespace QuickInk.App;

public partial class App : System.Windows.Application
{
    private SingleInstanceService? _singleInstance;
    private SettingsStore? _settingsStore;
    private AppSettings? _settings;
    private GlobalHotkeyService? _hotkeyService;
    private OverlayCoordinator? _coordinator;
    private TrayController? _tray;
    private SettingsWindow? _openSettingsWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new SingleInstanceService();
        if (!_singleInstance.IsPrimaryInstance)
        {
            _singleInstance.SignalPrimaryInstance();
            _singleInstance.Dispose();
            Shutdown(0);
            return;
        }

        _settingsStore = new SettingsStore();
        _settings = _settingsStore.Load();
        StartupService.SetEnabled(_settings.LaunchAtStartup);

        _coordinator = new OverlayCoordinator(_settings, _settingsStore);
        _tray = new TrayController(_settings);
        _hotkeyService = new GlobalHotkeyService();

        _hotkeyService.HotkeyPressed += (_, _) => Dispatcher.Invoke(() => _coordinator.ToggleFromHotkey());
        _singleInstance.SecondInstanceSignaled += (_, _) => Dispatcher.Invoke(() => _coordinator.ToggleFromHotkey());

        _coordinator.StateChanged += (_, state) => _tray.UpdateState(state);
        _coordinator.OpenSettingsRequested += (_, _) => OpenSettings();

        _tray.ToggleDrawRequested += (_, _) => _coordinator.ToggleFromHotkey();
        _tray.SettingsRequested += (_, _) => OpenSettings();
        _tray.ResetToolbarRequested += (_, _) => _coordinator.ResetToolbarPosition();
        _tray.ExitRequested += (_, _) => ExitApplication();

        RegisterCurrentHotkey(showBalloonOnFailure: true);
    }

    private void RegisterCurrentHotkey(bool showBalloonOnFailure)
    {
        if (_settings is null || _hotkeyService is null)
            return;

        if (!HotkeyBinding.TryParse(_settings.ToggleHotkey, out var binding))
            binding = HotkeyBinding.Default;

        if (!_hotkeyService.Register(binding) && showBalloonOnFailure)
        {
            _tray?.ShowBalloon(
                LocalizationService.Get("HotkeyConflictTitle", _settings.Language),
                LocalizationService.Format("HotkeyConflictBody", _settings.Language, binding.ToDisplayString()));
        }
    }

    private void OpenSettings()
    {
        if (_settings is null || _settingsStore is null || _coordinator is null || _tray is null || _hotkeyService is null)
            return;

        if (_openSettingsWindow is not null)
        {
            _openSettingsWindow.Activate();
            return;
        }

        _openSettingsWindow = new SettingsWindow(
            _settings,
            pauseGlobalHotkey: () => _hotkeyService.Unregister(),
            resumeGlobalHotkey: () => RegisterCurrentHotkey(showBalloonOnFailure: false));

        var saved = _openSettingsWindow.ShowDialog() == true;
        if (saved)
        {
            _settings = _openSettingsWindow.ResultSettings;
            _settingsStore.Save(_settings);
            StartupService.SetEnabled(_settings.LaunchAtStartup);
            _coordinator.ApplySettings(_settings);
            _tray.UpdateLocalization(_settings);
            RegisterCurrentHotkey(showBalloonOnFailure: true);
        }

        _openSettingsWindow = null;
    }

    private void ExitApplication()
    {
        _hotkeyService?.Dispose();
        _coordinator?.Dispose();
        _tray?.Dispose();
        _singleInstance?.Dispose();
        Shutdown(0);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _coordinator?.Dispose();
        _tray?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
