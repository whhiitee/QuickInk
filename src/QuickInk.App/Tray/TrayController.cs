using System.Drawing;
using System.Windows.Forms;
using QuickInk.App.Interop;
using QuickInk.Core.Models;
using QuickInk.Core.Services;

namespace QuickInk.App.Tray;

/// <summary>
/// Manages the Windows system tray icon and context menu.
/// </summary>
public sealed class TrayController : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _drawItem;
    private readonly ToolStripMenuItem _settingsItem;
    private readonly ToolStripMenuItem _resetToolbarItem;
    private readonly ToolStripMenuItem _exitItem;
    private Icon _idleIcon;
    private Icon _activeIcon;

    public event EventHandler? ToggleDrawRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? ResetToolbarRequested;
    public event EventHandler? ExitRequested;

    public TrayController(AppSettings settings)
    {
        _idleIcon = IconFactory.CreateTrayIcon(isActive: false);
        _activeIcon = IconFactory.CreateTrayIcon(isActive: true);

        _drawItem = new ToolStripMenuItem();
        _settingsItem = new ToolStripMenuItem();
        _resetToolbarItem = new ToolStripMenuItem();
        _exitItem = new ToolStripMenuItem();

        _drawItem.Click += (_, _) => ToggleDrawRequested?.Invoke(this, EventArgs.Empty);
        _settingsItem.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _resetToolbarItem.Click += (_, _) => ResetToolbarRequested?.Invoke(this, EventArgs.Empty);
        _exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        var menu = new ContextMenuStrip();
        menu.Items.Add(_drawItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_settingsItem);
        menu.Items.Add(_resetToolbarItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _idleIcon,
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ToggleDrawRequested?.Invoke(this, EventArgs.Empty);
        };

        UpdateLocalization(settings);
    }

    public void UpdateState(OverlayState state)
    {
        _notifyIcon.Icon = state == OverlayState.Hidden ? _idleIcon : _activeIcon;
    }

    public void UpdateLocalization(AppSettings settings)
    {
        var lang = settings.Language;
        _drawItem.Text = $"{LocalizationService.Get("TrayStartDrawing", lang)} ({settings.ToggleHotkey})";
        _settingsItem.Text = LocalizationService.Get("TraySettings", lang);
        _resetToolbarItem.Text = LocalizationService.Get("TrayResetToolbar", lang);
        _exitItem.Text = LocalizationService.Get("TrayExit", lang);

        var tooltip = LocalizationService.Format("TrayTooltip", lang, settings.ToggleHotkey);
        _notifyIcon.Text = tooltip.Length > 63 ? tooltip[..63] : tooltip;
    }

    public void ShowBalloon(string title, string message, ToolTipIcon icon = ToolTipIcon.Warning)
    {
        _notifyIcon.ShowBalloonTip(4000, title, message, icon);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _idleIcon.Dispose();
        _activeIcon.Dispose();
    }
}
