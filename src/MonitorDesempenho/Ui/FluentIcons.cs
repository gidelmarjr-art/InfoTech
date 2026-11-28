using System;
using System.Drawing;

namespace MonitorDesempenho.Ui;

/// <summary>
/// Ícones do próprio Windows 11 (fonte "Segoe Fluent Icons"), desenhados como texto: sem imagens
/// embutidas no app. No Windows 10 cai para "Segoe MDL2 Assets", que tem os mesmos códigos.
/// </summary>
internal static class FluentIcons
{
    public const string Home = "";
    public const string Chart = "";
    public const string Color = "";
    public const string Settings = "";
    public const string Info = "";
    public const string Monitor = "";
    public const string Lock = "";
    public const string Pin = "";
    public const string Admin = "";
    public const string Power = "";
    public const string CheckMark = "";
    public const string ChevronRight = "";
    public const string ChevronUp = "";
    public const string ChevronDown = "";
    public const string Processing = "";
    public const string Thermometer = "";
    public const string Memory = "";
    public const string Layout = "";
    public const string Brightness = "";
    public const string FontSize = "";
    public const string Opacity = "";
    public const string Compact = "";
    public const string Clock = "";
    public const string Warning = "";
    public const string Startup = "";
    public const string Folder = "";
    public const string Gpu = "";

    private static string? _familyName;

    /// <summary>Nome da fonte de ícones disponível nesta máquina.</summary>
    public static string FamilyName => _familyName ??= ResolveFamily();

    /// <summary>Cria a fonte de ícones. Quem chama é dono do objeto (crie uma vez e reaproveite).</summary>
    public static Font CreateFont(float sizeInPoints) => new(FamilyName, sizeInPoints, FontStyle.Regular, GraphicsUnit.Point);

    private static string ResolveFamily()
    {
        foreach (string name in new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
        {
            try
            {
                using var family = new FontFamily(name);
                return name;
            }
            catch (ArgumentException)
            {
                // Fonte não instalada; tenta a próxima.
            }
        }

        return "Segoe UI Symbol";
    }
}
