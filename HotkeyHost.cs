using System.Windows;
using System.Windows.Interop;

namespace KillAny;

internal sealed class HotkeyHost : IDisposable
{
    private HwndSource? _source;
    private readonly HashSet<int> _registered = new();

    public event Action<int>? HotkeyPressed;

    public HotkeyHost()
    {
        var parameters = new HwndSourceParameters("KillAnyMessageWindow")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0,
            ExtendedWindowStyle = 0,
            ParentWindow = NativeMethods.HWND_MESSAGE
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public bool Register(int id, Hotkey hotkey)
    {
        if (_source is null)
            return false;

        int virtualKey = System.Windows.Input.KeyInterop.VirtualKeyFromKey(hotkey.Key);
        uint modifiers = (uint)hotkey.Modifiers | NativeMethods.MOD_NOREPEAT;

        bool ok = NativeMethods.RegisterHotKey(_source.Handle, id, modifiers, (uint)virtualKey);
        if (ok)
            _registered.Add(id);

        return ok;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            handled = true;
            int id = wParam.ToInt32();
            try
            {
                HotkeyPressed?.Invoke(id);
            }
            catch (Exception ex)
            {
                Logger.Error($"Hotkey callback failed (id={id})", ex);
            }
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_source is null)
            return;

        foreach (int id in _registered)
        {
            try
            {
                NativeMethods.UnregisterHotKey(_source.Handle, id);
            }
            catch
            {
                // Ignore errors during shutdown.
            }
        }

        _registered.Clear();
        _source.RemoveHook(WndProc);
        _source.Dispose();
        _source = null;
    }
}
