using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using MonitorDesempenho.Sensors;
using MonitorDesempenho.Settings;
using MonitorDesempenho.Ui;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>Sobre: versão, arquivo de configurações, requisitos da temperatura da CPU e bibliotecas.</summary>
internal sealed class AboutPage : SettingsPage
{
    public AboutPage(SettingsSession session)
        : base("Sobre", session)
    {
        Version? version = Assembly.GetExecutingAssembly().GetName().Version;
        string versionText = version is null ? "" : $"{version.Major}.{version.Minor}.{version.Build}";

        AddCard(FluentIcons.Info, "Monitor de Desempenho " + versionText,
            "Widget leve de CPU, GPU e RAM para Windows 11. Sem rede e sem telemetria.");

        AddSection("Temperatura da CPU");
        bool pawnIo = CpuTemperatureSupport.IsPawnIoInstalled();
        SettingsCard tempCard = AddCard(
            FluentIcons.Thermometer,
            pawnIo ? "Driver PawnIO instalado" : "Driver PawnIO não instalado",
            pawnIo
                ? "Use \"Reiniciar como administrador\" no menu da bandeja."
                : "Sem ele, nenhum app consegue ler a temperatura da CPU.",
            CreateButton("Abrir site do PawnIO", () => OpenShell(CpuTemperatureSupport.PawnIoUrl)));
        tempCard.DescriptionIsWarning = !pawnIo;

        AddSection("Arquivos");
        AddCard(FluentIcons.Folder, "Arquivo de configurações", SettingsStore.FilePath,
            CreateButton("Abrir pasta", () => OpenShell(SettingsStore.DirectoryPath)));

        AddSection("Leveza");
        AddCard(FluentIcons.Memory, "Esta janela roda em um processo separado",
            "Ao fechar, ela encerra por completo e não aumenta a memória do widget.");
        AddCard(FluentIcons.Chart, "LibreHardwareMonitorLib (MPL-2.0)",
            "Usada só para temperaturas e carregada apenas quando alguma temperatura está ligada.");
    }

    private static Button CreateButton(string text, Action onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.System,
            Font = SettingsTheme.Body,
        };
        button.Click += (_, _) => onClick();
        return button;
    }

    private static void OpenShell(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception)
        {
            // Sem navegador/Explorer disponível: não faz nada.
        }
    }
}
