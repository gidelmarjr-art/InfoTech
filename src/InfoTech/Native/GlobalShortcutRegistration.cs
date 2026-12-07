using System;
using System.Windows.Forms;
using InfoTech.Settings;
namespace InfoTech.Native;
internal sealed class GlobalShortcutRegistration : IDisposable
{
    private const int Id = 0x494E46; private nint _handle; private bool _registered; private string _value = string.Empty;
    public bool Configure(nint handle, bool enabled, string value)
    {
        if (_handle == handle && _value == value && _registered == enabled) return true;
        Dispose(); _handle = handle; _value = value; if (!enabled) return true;
        if (!GlobalShortcutCombination.TryParse(value, out GlobalShortcutCombination shortcut)) return false;
        _registered = NativeMethods.RegisterHotKey(handle, Id, shortcut.Modifiers | NativeMethods.MOD_NOREPEAT, (uint)shortcut.Key); return _registered;
    }
    public bool IsHotKeyMessage(Message message) => message.Msg == NativeMethods.WM_HOTKEY && message.WParam == (nint)Id;
    public void Dispose() { if (_registered && _handle != 0) NativeMethods.UnregisterHotKey(_handle, Id); _registered = false; }
}
