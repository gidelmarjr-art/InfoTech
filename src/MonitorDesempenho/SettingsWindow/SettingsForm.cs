using System;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>
/// Janela de personalização (≈ 960 × 610 px, RF-11). Só existe no modo <c>--settings</c>, em processo
/// separado do widget (decisão D-07). Esqueleto da Fase 1: menu lateral e área de conteúdo.
/// Fase 4: cartões e interruptores de cada seção, prévia ao vivo e gravação no settings.json.
/// </summary>
internal sealed class SettingsForm : Form
{
    private static readonly string[] SectionNames = ["Início", "Métricas", "Aparência", "Comportamento", "Sobre"];

    private static readonly Color SidebarColor = Color.FromArgb(243, 243, 243);
    private static readonly Color ContentColor = Color.FromArgb(249, 249, 249);
    private static readonly Color SelectedColor = Color.FromArgb(228, 228, 228);

    private readonly Label _titleLabel;
    private readonly Label _bodyLabel;
    private readonly Button[] _sectionButtons;

    public SettingsForm()
    {
        Text = "Configurações — Monitor de Desempenho";
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        ClientSize = new Size(960, 610);
        MinimumSize = new Size(640, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.75f);
        BackColor = ContentColor;

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(36, 28, 36, 28),
            BackColor = ContentColor,
        };

        _bodyLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 60,
            ForeColor = Color.FromArgb(96, 96, 96),
        };

        _titleLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 52,
            Font = new Font("Segoe UI Semibold", 20f),
        };

        // Com Dock = Top, o último adicionado fica em cima.
        content.Controls.Add(_bodyLabel);
        content.Controls.Add(_titleLabel);

        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 240,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(8, 16, 8, 8),
            BackColor = SidebarColor,
        };

        _sectionButtons = new Button[SectionNames.Length];
        for (int i = 0; i < SectionNames.Length; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = SectionNames[i],
                Width = 220,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Margin = new Padding(0, 0, 0, 2),
                BackColor = SidebarColor,
                Cursor = Cursors.Hand,
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (_, _) => SelectSection(index);

            _sectionButtons[i] = button;
            sidebar.Controls.Add(button);
        }

        Controls.Add(content);
        Controls.Add(sidebar);

        SelectSection(0);
    }

    private void SelectSection(int index)
    {
        for (int i = 0; i < _sectionButtons.Length; i++)
        {
            _sectionButtons[i].BackColor = i == index ? SelectedColor : SidebarColor;
        }

        _titleLabel.Text = SectionNames[index];
        _bodyLabel.Text = "Em construção. Esta seção será implementada na Fase 4.";
    }
}
