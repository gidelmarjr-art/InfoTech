using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using InfoTech.Rendering;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>Aparência: layout, tema, cor de destaque, opacidade, tamanho do texto e modo compacto (RF-14).</summary>
internal sealed class AppearancePage : SettingsPage
{
    private static readonly (string Hex, string Name)[] Accents =
    [
        ("#4CC2FF", "Azul"),
        ("#6CCB5F", "Verde"),
        ("#FFB900", "Amarelo"),
        ("#FF8C00", "Laranja"),
        ("#E74856", "Vermelho"),
        ("#B4A0FF", "Roxo"),
        ("#FFFFFF", "Branco"),
    ];

    private static readonly double[] FontScales = [0.8, 0.9, 1.0, 1.15, 1.3, 1.5, 1.75, 2.0];

    private readonly List<ColorSwatch> _swatches = new();
    private readonly SettingsCard _accentCard;

    public AppearancePage(SettingsSession session)
        : base("Aparência", session)
    {
        var s = session.Settings;

        AddSection("Widget");
        AddCard(FluentIcons.Layout, "Layout", "Métricas lado a lado ou uma embaixo da outra",
            CreateCombo(["Horizontal", "Vertical"], s.Layout == "vertical" ? 1 : 0,
                i => s.Layout = i == 1 ? "vertical" : "horizontal"));

        AddCard(FluentIcons.Brightness, "Tema", "Cor de fundo e do texto do widget",
            CreateCombo(["Escuro", "Claro", "Conforme o sistema"], s.Theme switch { "light" => 1, "system" => 2, _ => 0 },
                i => s.Theme = i switch { 1 => "light", 2 => "system", _ => "dark" }));

        _accentCard = AddCard(
            FluentIcons.Color,
            "Cor de destaque",
            AccentDescription(s.AccentColor),
            CreateAccentPicker());

        AddCard(FluentIcons.Opacity, "Opacidade", "Transparência do fundo do widget", CreateOpacitySlider());

        int scaleIndex = Array.FindIndex(FontScales, v => Math.Abs(v - s.FontScale) < 0.01);
        AddCard(FluentIcons.FontSize, "Tamanho do texto", null,
            CreateCombo(Array.ConvertAll(FontScales, v => ((int)Math.Round(v * 100)).ToString(CultureInfo.InvariantCulture) + "%"),
                scaleIndex < 0 ? 2 : scaleIndex,
                i => s.FontScale = FontScales[i], width: 120));

        AddCard(FluentIcons.Compact, "Modo compacto", "Mostra só as porcentagens, sem as temperaturas",
            CreateToggle(s.Compact, on => s.Compact = on));

        AddSection("Janela de configurações");
        AddCard(FluentIcons.Brightness, "Tema desta janela", "Claro, escuro ou igual ao do Windows",
            CreateCombo(["Conforme o sistema", "Claro", "Escuro"], ThemeIndex(s.SettingsWindowTheme), ChangeWindowTheme));
    }

    private static int ThemeIndex(string mode) => mode switch
    {
        SettingsTheme.ModeLight => 1,
        SettingsTheme.ModeDark => 2,
        _ => 0,
    };

    private void ChangeWindowTheme(int index)
    {
        Session.Settings.SettingsWindowTheme = index switch
        {
            1 => SettingsTheme.ModeLight,
            2 => SettingsTheme.ModeDark,
            _ => SettingsTheme.ModeSystem,
        };

        // Recria a janela com o novo tema depois que a lista terminar de fechar.
        if (FindForm() is SettingsForm form)
        {
            BeginInvoke(form.RestartWithNewTheme);
        }
    }

    private Control CreateAccentPicker()
    {
        var swatchRow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = SettingsTheme.Card,
        };

        foreach ((string hex, string name) in Accents)
        {
            Color color = WidgetRenderer.ParseColor(hex, Color.White);
            var swatch = new ColorSwatch(color, name)
            {
                Selected = string.Equals(hex, Session.Settings.AccentColor, StringComparison.OrdinalIgnoreCase),
            };
            swatch.Click += (_, _) => SelectAccent(hex);
            _swatches.Add(swatch);
            swatchRow.Controls.Add(swatch);
        }

        var custom = new Button
        {
            Text = "Personalizar cor…",
            AutoSize = true,
            FlatStyle = FlatStyle.System,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 2, 0, 0),
        };
        custom.Click += (_, _) => PickCustomColor();

        var picker = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.TopDown,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = SettingsTheme.Card,
        };
        picker.Controls.Add(swatchRow);
        picker.Controls.Add(custom);
        return picker;
    }

    private void SelectAccent(string hex)
    {
        Session.Settings.AccentColor = hex.ToUpperInvariant();
        for (int i = 0; i < Accents.Length; i++)
        {
            _swatches[i].Selected = string.Equals(Accents[i].Hex, hex, StringComparison.OrdinalIgnoreCase);
        }

        _accentCard.Description = AccentDescription(hex);
        Session.Commit();
    }

    private static string AccentDescription(string hex) => $"Cor dos rótulos · {AccentName(hex)} selecionado";

    private static string AccentName(string hex)
    {
        foreach ((string knownHex, string name) in Accents)
        {
            if (string.Equals(knownHex, hex, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        return "Personalizada";
    }

    private void PickCustomColor()
    {
        using var dialog = new ColorDialog
        {
            FullOpen = true,
            Color = WidgetRenderer.ParseColor(Session.Settings.AccentColor, Color.White),
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Color c = dialog.Color;
            SelectAccent("#" + c.R.ToString("X2", CultureInfo.InvariantCulture)
                + c.G.ToString("X2", CultureInfo.InvariantCulture)
                + c.B.ToString("X2", CultureInfo.InvariantCulture));
        }
    }

    private Control CreateOpacitySlider()
    {
        int percent = (int)Math.Round(Session.Settings.Opacity * 100);

        var value = new Label
        {
            AutoSize = false,
            Width = 48,
            Height = 28,
            TextAlign = ContentAlignment.MiddleRight,
            Text = percent.ToString(CultureInfo.InvariantCulture) + "%",
            Font = SettingsTheme.Body,
            ForeColor = SettingsTheme.Text,
        };

        var slider = new TrackBar
        {
            Minimum = 30,
            Maximum = 100,
            TickFrequency = 10,
            SmallChange = 5,
            LargeChange = 10,
            Value = Math.Clamp(percent, 30, 100),
            Width = 220,
            AutoSize = false,
            Height = 32,
            TickStyle = TickStyle.None,
            BackColor = SettingsTheme.Card,
        };

        slider.ValueChanged += (_, _) =>
        {
            value.Text = slider.Value.ToString(CultureInfo.InvariantCulture) + "%";
            Session.Settings.Opacity = slider.Value / 100.0;
            Session.Commit();
        };

        return CreateRow(value, slider);
    }
}
