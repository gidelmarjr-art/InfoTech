namespace MonitorDesempenho.Settings;

/// <summary>Limites de alerta (mudar de cor acima de um valor). Usado na Fase 5.</summary>
internal sealed class AlertSettings
{
    public int TempWarnC { get; set; } = 80;
}
