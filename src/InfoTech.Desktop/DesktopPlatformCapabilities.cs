using System;
using InfoTech.Runtime;

namespace InfoTech;

/// <summary>
/// Declara apenas capacidades que este host realmente entrega. A detecção ocorre uma vez ao abrir
/// o processo; não consulta o compositor ou o sistema no ciclo de sensores.
/// </summary>
internal sealed class DesktopPlatformCapabilities : IPlatformCapabilities
{
    private readonly bool _isLinux;
    private readonly bool _isMacOs;
    private readonly bool _hasX11Compatibility;

    private DesktopPlatformCapabilities(bool isLinux, bool isMacOs, bool hasX11Compatibility)
    {
        _isLinux = isLinux;
        _isMacOs = isMacOs;
        _hasX11Compatibility = hasX11Compatibility;
    }

    public static DesktopPlatformCapabilities CreateForCurrentPlatform() => new(
        OperatingSystem.IsLinux(),
        OperatingSystem.IsMacOS(),
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY")));

    internal static DesktopPlatformCapabilities CreateForTesting(bool isLinux, bool isMacOs, bool hasX11Compatibility) =>
        new(isLinux, isMacOs, hasX11Compatibility);

    public PlatformCapability Get(PlatformFeature feature) => feature switch
    {
        PlatformFeature.AlwaysOnTop when _isLinux && _hasX11Compatibility => Available("Solicitação enviada ao XWayland; o gerenciador de janelas ainda pode ajustar a prioridade."),
        PlatformFeature.AlwaysOnTop when _isMacOs => Available("O macOS trata o widget como janela flutuante, sujeito às regras do espaço de trabalho."),
        PlatformFeature.AlwaysOnTop => Unavailable("O compositor Wayland atual não permite garantir uma janela sempre acima."),
        PlatformFeature.WidgetDrag when _isLinux && _hasX11Compatibility => Available("Arraste disponível pelo backend XWayland."),
        PlatformFeature.WidgetDrag when _isMacOs => Available("Arraste disponível pela janela nativa do macOS."),
        PlatformFeature.WidgetDrag => Unavailable("O compositor Wayland atual não garante o arraste de uma janela sem borda."),
        PlatformFeature.TrayMenu => Unavailable("Este host usa o menu do botão direito do widget; integração de bandeja será adicionada quando houver adaptador nativo."),
        PlatformFeature.GlobalShortcut => Unavailable(_isMacOs
            ? "O macOS exige integração e permissões de acessibilidade ainda não implementadas."
            : "Wayland/XWayland não oferece um atalho global portátil e seguro neste host."),
        PlatformFeature.ClickThrough => Unavailable(_isMacOs
            ? "A passagem de clique no macOS requer adaptação nativa ainda não implementada."
            : "Wayland e XWayland não oferecem passagem de clique portátil neste host."),
        PlatformFeature.FocusMode => Unavailable(_isMacOs
            ? "A observação de tela cheia do macOS será adicionada por integração nativa posterior."
            : "O host não observa outras janelas: não há tentativa de contornar as restrições do compositor."),
        PlatformFeature.SmartPositioning => Unavailable("A posição por monitor ainda não é fornecida pelo adaptador deste desktop."),
        PlatformFeature.AutoStart => Unavailable(_isMacOs
            ? "O registro como Login Item exige integração nativa posterior."
            : "A criação de arquivo .desktop será adicionada quando o pacote Linux estiver validado."),
        PlatformFeature.ElevatedStart => Unavailable("Esta plataforma não solicita elevação automática nesta fase."),
        PlatformFeature.TemperatureNotifications => Unavailable(_isMacOs
            ? "A base macOS não expõe temperaturas nesta fase."
            : "O adaptador de notificações nativas Linux ainda não foi habilitado."),
        _ => Unavailable("Recurso não suportado neste ambiente."),
    };

    private static PlatformCapability Available(string description) => new(true, description);

    private static PlatformCapability Unavailable(string description) => new(false, description);
}
