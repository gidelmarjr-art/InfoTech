using System;
using System.Drawing;
using System.Windows.Forms;
using InfoTech.Native;
using InfoTech.SettingsWindow;

namespace InfoTech.Updates;

/// <summary>Diálogo de atualização que respeita a paleta clara ou escura das Configurações.</summary>
internal sealed class UpdatePromptDialog : Form
{
    private UpdatePromptDialog(string message, string primaryText, bool showPrimary, bool warning)
    {
        Text = "Atualizações — InfoTech";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = SettingsTheme.Body;
        BackColor = SettingsTheme.Window;
        ForeColor = SettingsTheme.Text;
        Padding = new Padding(24, 20, 24, 18);

        var icon = new Label
        {
            AutoSize = false,
            Location = new Point(24, 22),
            Size = new Size(34, 34),
            Font = SettingsTheme.Icon,
            ForeColor = warning ? SettingsTheme.Warning : SettingsTheme.Accent,
            Text = warning ? "\uE7BA" : "\uE946",
            TextAlign = ContentAlignment.MiddleCenter,
        };
        var heading = new Label
        {
            AutoSize = true,
            Location = new Point(68, 22),
            Font = SettingsTheme.Section,
            ForeColor = SettingsTheme.Text,
            Text = warning ? "Não foi possível concluir" : "Atualização do InfoTech",
        };
        var content = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(470, 0),
            Location = new Point(68, 54),
            Font = SettingsTheme.Body,
            ForeColor = SettingsTheme.SubText,
            Text = message,
        };
        Controls.Add(icon);
        Controls.Add(heading);
        Controls.Add(content);

        int contentBottom = content.Bottom + 22;
        int height = Math.Clamp(contentBottom + 64, 190, 450);
        ClientSize = new Size(570, height);

        var separator = new Panel
        {
            BackColor = SettingsTheme.CardBorder,
            Location = new Point(0, height - 64),
            Size = new Size(ClientSize.Width, 1),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
        };
        Controls.Add(separator);

        var secondary = CreateButton(showPrimary ? "Agora não" : "Fechar", false);
        secondary.DialogResult = DialogResult.Cancel;
        secondary.Location = new Point(ClientSize.Width - secondary.Width - 20, height - secondary.Height - 17);
        secondary.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        Controls.Add(secondary);
        CancelButton = secondary;

        if (showPrimary)
        {
            var primary = CreateButton(primaryText, true);
            primary.DialogResult = DialogResult.OK;
            primary.Location = new Point(secondary.Left - primary.Width - 8, secondary.Top);
            primary.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            Controls.Add(primary);
            AcceptButton = primary;
        }
    }

    public static bool Confirm(IWin32Window? owner, string message, string primaryText)
    {
        PrepareTheme(owner);
        using var dialog = new UpdatePromptDialog(message, primaryText, showPrimary: true, warning: false);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }

    public static void ShowInfo(IWin32Window? owner, string message, bool warning)
    {
        PrepareTheme(owner);
        using var dialog = new UpdatePromptDialog(message, string.Empty, showPrimary: false, warning);
        dialog.ShowDialog(owner);
    }

    public static bool ConfirmWarning(IWin32Window? owner, string message, string primaryText)
    {
        PrepareTheme(owner);
        using var dialog = new UpdatePromptDialog(message, primaryText, showPrimary: true, warning: true);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = SettingsTheme.IsDark ? 1 : 0;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
    }

    private static void PrepareTheme(IWin32Window? owner)
    {
        if (owner is not SettingsForm)
        {
            SettingsTheme.Apply(SettingsTheme.SystemUsesDarkTheme());
        }
    }

    internal static Button CreateButton(string text, bool primary)
    {
        var button = new Button
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(104, 34),
            Padding = new Padding(12, 0, 12, 0),
            Text = text,
            Font = SettingsTheme.Body,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? SettingsTheme.Accent : SettingsTheme.Card,
            ForeColor = primary && !SettingsTheme.IsDark ? Color.White : SettingsTheme.Text,
            Cursor = Cursors.Hand,
        };
        button.FlatAppearance.BorderColor = primary ? SettingsTheme.Accent : SettingsTheme.CardBorder;
        button.FlatAppearance.MouseOverBackColor = primary ? SettingsTheme.Accent : SettingsTheme.CardHover;
        return button;
    }
}
