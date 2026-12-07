using System;
using System.Drawing;

namespace InfoTech.Ui;

/// <summary>
/// Ícones do próprio Windows 11 (fonte "Segoe Fluent Icons"), desenhados como texto: sem imagens
/// embutidas no app. No Windows 10 cai para "Segoe MDL2 Assets", que tem os mesmos códigos.
/// </summary>
internal static class FluentIcons
{
    public const string Home = "\uE80F";
    public const string Chart = "\uE9D9";
    public const string Color = "\uE790";
    public const string Settings = "\uE713";
    public const string Info = "\uE946";
    public const string Monitor = "\uE7F4";
    public const string View = "\uE890";
    public const string Hide = "\uED1A";
    public const string Lock = "\uE72E";
    public const string Mouse = "\uE962";
    public const string Pin = "\uE718";
    public const string Admin = "\uE7EF";
    public const string Power = "\uE7E8";
    public const string CheckMark = "\uE73E";
    public const string ChevronRight = "\uE76C";
    public const string ChevronUp = "\uE70E";
    public const string ChevronDown = "\uE70D";
    public const string Processing = "\uE950";
    public const string Thermometer = "\uE9CA";
    public const string Memory = "\uE964";
    public const string Layout = "\uF246";
    public const string Brightness = "\uE706";
    public const string FontSize = "\uE8E9";
    public const string Opacity = "\uEF1F";
    public const string Clock = "\uE823";
    public const string Warning = "\uE7BA";
    public const string Startup = "\uE7B5";
    public const string Folder = "\uE838";
    public const string Save = "\uE74E";
    public const string Gpu = "\uF211";
    public const string Update = "\uE895";
    public const string Keyboard = "\uE765";
    public const string Focus = "\uE71E";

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
