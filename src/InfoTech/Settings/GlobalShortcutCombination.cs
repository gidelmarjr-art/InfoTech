using System;
using System.Windows.Forms;
using InfoTech.Native;
namespace InfoTech.Settings;
internal readonly record struct GlobalShortcutCombination(uint Modifiers, Keys Key)
{
    public const string DefaultText = "Ctrl+Alt+I";
    public string DisplayText => ((Modifiers & NativeMethods.MOD_CONTROL) != 0 ? "Ctrl + " : "") + ((Modifiers & NativeMethods.MOD_ALT) != 0 ? "Alt + " : "") + ((Modifiers & NativeMethods.MOD_SHIFT) != 0 ? "Shift + " : "") + ((Modifiers & NativeMethods.MOD_WIN) != 0 ? "Win + " : "") + Key;
    public static bool TryParse(string? value, out GlobalShortcutCombination result)
    {
        result = default; if (string.IsNullOrWhiteSpace(value)) return false;
        string[] parts = value.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2 || !Enum.TryParse(parts[^1], true, out Keys key) || !((key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9) || (key >= Keys.F1 && key <= Keys.F12))) return false;
        uint modifiers = 0; foreach (string part in parts[..^1]) modifiers |= part.ToLowerInvariant() switch { "ctrl" or "control" => NativeMethods.MOD_CONTROL, "alt" => NativeMethods.MOD_ALT, "shift" => NativeMethods.MOD_SHIFT, "win" or "windows" => NativeMethods.MOD_WIN, _ => 0 };
        if (modifiers == 0) return false; result = new(modifiers, key); return true;
    }
    public static GlobalShortcutCombination Default() { TryParse(DefaultText, out GlobalShortcutCombination value); return value; }
}
