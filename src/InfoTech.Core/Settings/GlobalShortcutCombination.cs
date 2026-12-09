using System;
namespace InfoTech.Settings;
/// <summary>CombinaÃ§Ã£o portÃ¡vel de atalho. O host traduz a tecla virtual para sua API nativa.</summary>
internal readonly record struct GlobalShortcutCombination(uint Modifiers, uint Key)
{
    public const string DefaultText = "Ctrl+Alt+I";
    public const uint ControlModifier = 0x0002;
    public const uint AltModifier = 0x0001;
    public const uint ShiftModifier = 0x0004;
    public const uint WinModifier = 0x0008;

    public string DisplayText => ((Modifiers & ControlModifier) != 0 ? "Ctrl + " : "") + ((Modifiers & AltModifier) != 0 ? "Alt + " : "") + ((Modifiers & ShiftModifier) != 0 ? "Shift + " : "") + ((Modifiers & WinModifier) != 0 ? "Win + " : "") + FormatKey(Key);

    public static bool TryParse(string? value, out GlobalShortcutCombination result)
    {
        result = default; if (string.IsNullOrWhiteSpace(value)) return false;
        string[] parts = value.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2 || !TryParseKey(parts[^1], out uint key)) return false;
        uint modifiers = 0; foreach (string part in parts[..^1]) modifiers |= part.ToLowerInvariant() switch { "ctrl" or "control" => ControlModifier, "alt" => AltModifier, "shift" => ShiftModifier, "win" or "windows" => WinModifier, _ => 0 };
        if (modifiers == 0) return false; result = new(modifiers, key); return true;
    }
    public static GlobalShortcutCombination Default() { TryParse(DefaultText, out GlobalShortcutCombination value); return value; }

    private static bool TryParseKey(string value, out uint key)
    {
        key = 0;
        if (value.Length == 1 && char.IsAsciiLetterOrDigit(value[0]))
        {
            key = char.ToUpperInvariant(value[0]);
            return true;
        }

        if (value.Length is 2 or 3 && value.StartsWith("F", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(value.AsSpan(1), out int functionKey) && functionKey is >= 1 and <= 12)
        {
            key = (uint)(0x70 + functionKey - 1);
            return true;
        }

        return false;
    }

    private static string FormatKey(uint key) => key switch
    {
        >= (uint)'A' and <= (uint)'Z' => ((char)key).ToString(),
        >= (uint)'0' and <= (uint)'9' => ((char)key).ToString(),
        >= 0x70 and <= 0x7B => $"F{key - 0x70 + 1}",
        _ => key.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };
}
