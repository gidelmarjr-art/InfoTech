namespace InfoTech.Settings;

/// <summary>Calcula o intervalo econômico sem criar timer ou consulta adicional.</summary>
internal static class EconomyModePolicy
{
    public const int EconomyIntervalMs = 3000;
    public static int GetEffectiveInterval(int configuredIntervalMs, bool enabled, bool onBattery, bool visible) =>
        enabled && (onBattery || !visible) ? System.Math.Max(configuredIntervalMs, EconomyIntervalMs) : configuredIntervalMs;
}
