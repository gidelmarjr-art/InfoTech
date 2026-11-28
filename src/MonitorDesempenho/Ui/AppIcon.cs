using System.Drawing;
using System.IO;

namespace MonitorDesempenho.Ui;

/// <summary>
/// Logo do app (Assets/app.ico, gerado por tools/gerar-icone.ps1), embutido no executável.
/// </summary>
internal static class AppIcon
{
    private const string ResourceName = "MonitorDesempenho.app.ico";

    /// <summary>Carrega o ícone no tamanho mais próximo do pedido. Quem chama é dono do objeto.</summary>
    public static Icon Load(Size size)
    {
        using Stream? stream = typeof(AppIcon).Assembly.GetManifestResourceStream(ResourceName);
        return stream is null ? (Icon)SystemIcons.Application.Clone() : new Icon(stream, size);
    }
}
