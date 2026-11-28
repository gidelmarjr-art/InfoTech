using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>
/// Base das seções: título grande e uma coluna de cartões com rolagem, que acompanha a largura da janela
/// (até um limite, como nas Configurações do Windows). Também traz atalhos para criar os controles comuns.
/// </summary>
internal abstract class SettingsPage : FlowLayoutPanel
{
    private const int MaxContentWidth = 1000;
    private const int BottomSpace = 40;

    // A rolagem do FlowLayoutPanel ignora o Padding de baixo: sem este espaçador, o último cartão
    // encosta na borda inferior ao rolar até o fim. Ele é mantido sempre como último controle.
    private readonly Control _bottomSpacer;

    protected SettingsPage(string title, SettingsSession session)
    {
        Session = session;
        Text = title;
        Dock = DockStyle.Fill;
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoScroll = true;
        BackColor = SettingsTheme.Window;
        // Respiro generoso nas bordas (pedido do usuário em 28/11/2026).
        Padding = new Padding(40, 24, 40, 0);

        _bottomSpacer = new Panel
        {
            Height = BottomSpace,
            Margin = Padding.Empty,
            BackColor = SettingsTheme.Window,
        };

        Controls.Add(new Label
        {
            Text = title,
            Font = SettingsTheme.PageTitle,
            ForeColor = SettingsTheme.Text,
            AutoSize = false,
            Height = 60,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, 0, 8),
        });

        Controls.Add(_bottomSpacer);
    }

    protected SettingsSession Session { get; }

    protected Label AddSection(string text)
    {
        var label = new Label
        {
            Text = text,
            Font = SettingsTheme.Section,
            ForeColor = SettingsTheme.Text,
            AutoSize = false,
            Height = 40,
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(2, 4, 0, 6),
        };
        Controls.Add(label);
        return label;
    }

    protected SettingsCard AddCard(string glyph, string title, string? description, Control? action = null, Action? onClick = null)
    {
        var card = new SettingsCard(glyph, title, description, action, onClick);
        Controls.Add(card);
        return card;
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        e.Control!.Width = ContentWidth() - e.Control.Margin.Horizontal;

        // _bottomSpacer ainda é nulo enquanto o título é adicionado no construtor.
        if (_bottomSpacer is not null && e.Control != _bottomSpacer && Controls.Contains(_bottomSpacer))
        {
            Controls.SetChildIndex(_bottomSpacer, Controls.Count - 1);
        }
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        HorizontalScroll.Maximum = 0; // nunca rola na horizontal
        int width = ContentWidth();
        SuspendLayout();
        foreach (Control control in Controls)
        {
            control.Width = width - control.Margin.Horizontal;
        }

        ResumeLayout();
    }

    /// <summary>
    /// Largura dos cartões. Sempre desconta a barra de rolagem vertical (mesmo quando ela ainda não
    /// apareceu), para os cartões nunca passarem da borda e não surgir rolagem horizontal.
    /// </summary>
    private int ContentWidth()
    {
        int scrollBar = VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth;
        int available = ClientSize.Width - Padding.Horizontal - scrollBar;
        return Math.Max(200, Math.Min(available, LogicalToDeviceUnits(MaxContentWidth)));
    }

    // ---- Atalhos para controles comuns ----

    protected ToggleSwitch CreateToggle(bool initial, Action<bool> onChanged)
    {
        var toggle = new ToggleSwitch(initial);
        toggle.CheckedChanged += (_, _) =>
        {
            onChanged(toggle.Checked);
            Session.Commit();
        };
        return toggle;
    }

    protected ComboBox CreateCombo(IReadOnlyList<string> options, int selectedIndex, Action<int> onChanged, int width = 200)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = width,
            Font = SettingsTheme.Body,
        };

        foreach (string option in options)
        {
            combo.Items.Add(option);
        }

        combo.SelectedIndex = Math.Clamp(selectedIndex, 0, options.Count - 1);
        combo.SelectedIndexChanged += (_, _) =>
        {
            onChanged(combo.SelectedIndex);
            Session.Commit();
        };
        return combo;
    }

    protected static FlowLayoutPanel CreateRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = SettingsTheme.Card,
        };

        foreach (Control control in controls)
        {
            control.Anchor = AnchorStyles.Left;
            row.Controls.Add(control);
        }

        return row;
    }
}
