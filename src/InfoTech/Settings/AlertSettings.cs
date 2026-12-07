namespace InfoTech.Settings;

/// <summary>Limites de alerta visual e de notificação de temperatura.</summary>
internal sealed class AlertSettings
{
    public int TempWarnC { get; set; } = 80;

    /// <summary>Opção explícita para não surpreender instalações atualizadas com notificações novas.</summary>
    public bool TemperatureNotificationsEnabled { get; set; }

}
