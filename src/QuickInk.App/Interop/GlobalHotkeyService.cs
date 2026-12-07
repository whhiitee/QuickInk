using System.Windows.Interop;
using QuickInk.Core.Models;

namespace QuickInk.App.Interop;

/// <summary>
/// Registers a system-wide Win32 global hotkey via a hidden message-only window.
/// </summary>
public sealed class GlobalHotkeyService : IDisposable
{
    private const int HotkeyId = 0x5149; // "QI"
    private readonly HwndSource _hwndSource;
    private bool _isRegistered;
    private bool _disposed;

    public event EventHandler? HotkeyPressed;

    public GlobalHotkeyService()
    {
        var parameters = new HwndSourceParameters("QuickInk_HotkeyWindow")
        {
            ParentWindow = NativeMethods.HWND_MESSAGE,
            Width = 0,
            Height = 0
        };

        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);
    }

    public bool Register(HotkeyBinding binding)
    {
        Unregister();

        if (!binding.IsValid)
            return false;

        var mods = (uint)binding.Modifiers | NativeMethods.MOD_NOREPEAT;
        _isRegistered = NativeMethods.RegisterHotKey(_hwndSource.Handle, HotkeyId, mods, (uint)binding.VirtualKey);
        return _isRegistered;
    }

    public void Unregister()
    {
        if (_isRegistered)
        {
            NativeMethods.UnregisterHotKey(_hwndSource.Handle, HotkeyId);
            _isRegistered = false;
        }
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam == HotkeyId)
        {
            handled = true;
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
        }
        return nint.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Unregister();
        _hwndSource.RemoveHook(WndProc);
        _hwndSource.Dispose();
    }
}
