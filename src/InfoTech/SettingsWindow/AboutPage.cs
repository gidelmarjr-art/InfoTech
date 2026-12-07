using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using InfoTech.Sensors;
using InfoTech.Settings;
using InfoTech.Ui;
using InfoTech.Updates;

namespace InfoTech.SettingsWindow;

/// <summary>Sobre: versão, arquivo de configurações, requisitos da temperatura da CPU e bibliotecas.</summary>
internal sealed class AboutPage : SettingsPage
{
    private readonly SettingsCard[] _diagnosticCards;
    private readonly SettingsCard _pawnIoCard;
    private readonly bool _pawnIoInstalled;

    public AboutPage(SettingsSession session, Action<int> navigate)
        : base("Sobre", session)
    {
        Version? version = Assembly.GetExecutingAssembly().GetName().Version;
        string versionText = version is null ? "" : $"{version.Major}.{version.Minor}.{version.Build}";

        AddCard(FluentIcons.Info, "InfoTech " + versionText,
            "Widget leve de CPU, GPU e RAM para Windows 11. Sem telemetria.");

        AddSection("Atualizações");
        AddCard(FluentIcons.Update, "Verificar atualizações", "Consulta o GitHub somente quando você clicar.",
            CreateButton("Verificar agora", CheckForUpdates));

        AddSection("Diagnóstico de sensores");
        AddCard(
            FluentIcons.Info,
            "Leituras e ações",
            "Explica os pré-requisitos de cada métrica sem iniciar sensores extras ou carregar a biblioteca de hardware.",
            CreateButton("Abrir Métricas", () => navigate(SettingsForm.MetricsSection)));

        _pawnIoInstalled = CpuTemperatureSupport.IsPawnIoInstalled();
        _diagnosticCards =
        [
            AddCard(FluentIcons.Processing, string.Empty, string.Empty),
            AddCard(FluentIcons.Gpu, string.Empty, string.Empty),
            AddCard(FluentIcons.Memory, string.Empty, string.Empty),
            AddCard(FluentIcons.Thermometer, string.Empty, string.Empty),
            AddCard(FluentIcons.Thermometer, string.Empty, string.Empty),
        ];

        AddSection("Driver da temperatura da CPU");
        _pawnIoCard = AddCard(
            FluentIcons.Thermometer,
            _pawnIoInstalled ? "Driver PawnIO instalado" : "Driver PawnIO não instalado",
            _pawnIoInstalled
                ? "Use \"Reiniciar como administrador\" no menu da bandeja."
                : "Sem ele, nenhum app consegue ler a temperatura da CPU.",
            CreateButton("Abrir site do PawnIO", () => OpenShell(CpuTemperatureSupport.PawnIoUrl)));
        _pawnIoCard.DescriptionIsWarning = !_pawnIoInstalled;

        session.Changed += RefreshSensorDiagnostics;
        RefreshSensorDiagnostics();

        AddSection("Arquivos");
        AddCard(FluentIcons.Folder, "Arquivo de configurações", SettingsStore.FilePath,
            CreateButton("Abrir pasta", () => OpenShell(SettingsStore.DirectoryPath)));

        AddSection("Backup das configurações");
        AddCard(FluentIcons.Save, "Exportar configurações",
            "Salva perfis, métricas, aparência e posição em um arquivo JSON escolhido por você.",
            CreateButton("Exportar", ExportSettings));
        AddCard(FluentIcons.Folder, "Importar configurações",
            "Restaura um backup válido imediatamente. A inicialização com o Windows é mantida por segurança.",
            CreateButton("Importar", ImportSettings));

        AddSection("Leveza");
        AddCard(FluentIcons.Memory, "Esta janela roda em um processo separado",
            "Ao fechar, ela encerra por completo e não aumenta a memória do widget.");
        AddCard(FluentIcons.Chart, "LibreHardwareMonitorLib (MPL-2.0)",
            "Usada só para temperaturas e carregada apenas quando alguma temperatura está ligada.");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Session.Changed -= RefreshSensorDiagnostics;
        }

        base.Dispose(disposing);
    }

    private void RefreshSensorDiagnostics()
    {
        string[] ids =
        [
            MetricIds.CpuUsage,
            MetricIds.GpuUsage,
            MetricIds.RamUsage,
            MetricIds.CpuTemp,
            MetricIds.GpuTemp,
        ];

        for (int index = 0; index < ids.Length; index++)
        {
            MetricSetting? metric = Session.Settings.Metrics.Find(candidate => candidate.Id == ids[index]);
            SensorDiagnostic diagnostic = SensorDiagnostics.Describe(ids[index], metric?.Enabled == true, _pawnIoInstalled);
            SettingsCard card = _diagnosticCards[index];
            card.Title = diagnostic.Title;
            card.Description = diagnostic.Description;
            card.DescriptionIsWarning = diagnostic.IsWarning;
            card.PerformLayout();
        }
    }

    private static Button CreateButton(string text, Action onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.System,
            Font = SettingsTheme.Body,
            Cursor = Cursors.Hand,
        };
        button.Click += (_, _) => onClick();
        return button;
    }

    private async void CheckForUpdates()
    {
        await UpdateDialog.ShowAsync(this);
    }

    private void ExportSettings()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Exportar configurações do InfoTech",
            Filter = "Arquivo de configurações do InfoTech (*.json)|*.json",
            DefaultExt = "json",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"InfoTech-configuracoes-{DateTime.Now:yyyy-MM-dd}.json",
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (SettingsStore.TryExport(dialog.FileName, Session.Settings))
        {
            MessageBox.Show(this, "Backup exportado com sucesso.", "InfoTech", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        MessageBox.Show(this, "Não foi possível exportar o arquivo escolhido.", "InfoTech", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void ImportSettings()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Importar configurações do InfoTech",
            Filter = "Arquivo de configurações do InfoTech (*.json)|*.json",
            DefaultExt = "json",
            CheckFileExists = true,
            CheckPathExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (!SettingsStore.TryImport(dialog.FileName, out AppSettings imported))
        {
            MessageBox.Show(this, "O arquivo não é um backup válido do InfoTech.", "InfoTech", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            "Substituir as preferências atuais pelas configurações do backup?\n\nA inicialização com o Windows será mantida como está.",
            "Importar configurações",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        if (Session.Import(imported))
        {
            MessageBox.Show(this, "Configurações restauradas. O widget foi atualizado.", "InfoTech", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        MessageBox.Show(this, "Não foi possível salvar as configurações importadas.", "InfoTech", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
