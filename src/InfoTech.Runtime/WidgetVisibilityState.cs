namespace InfoTech.Runtime;

/// <summary>
/// Mantém somente os motivos automáticos de ocultação. O host decide como materializar visibilidade,
/// preservando a diferença entre ocultar manualmente e ocultar por foco ou ausência de métricas.
/// </summary>
internal sealed class WidgetVisibilityState
{
    public bool IsHiddenForNoMetrics { get; private set; }

    public bool IsHiddenForFocusMode { get; private set; }

    public void HideForNoMetrics() => IsHiddenForNoMetrics = true;

    public void RestoreMetrics() => IsHiddenForNoMetrics = false;

    public void HideForFocusMode() => IsHiddenForFocusMode = true;

    public void RestoreFocusMode() => IsHiddenForFocusMode = false;

    public void ResetAutomaticReasons()
    {
        IsHiddenForNoMetrics = false;
        IsHiddenForFocusMode = false;
    }
}
