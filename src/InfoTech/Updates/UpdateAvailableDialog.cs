using System;
using System.Drawing;
using System.Windows.Forms;
using InfoTech.Native;
using InfoTech.SettingsWindow;
using InfoTech.Ui;

namespace InfoTech.Updates;

/// <summary>Exibe as notas completas da Release em uma região rolável, sem limitar o tamanho do texto.</summary>
internal sealed class UpdateAvailableDialog : Form
{
    private readonly Font _boldFont;
    private readonly Font _italicFont;
    private readonly Font _codeFont;

    private UpdateAvailableDialog(UpdateRelease release, string primaryText)
    {
        Text = "Atualizações — InfoTech";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = SettingsTheme.Body;
        BackColor = SettingsTheme.Window;
        ForeColor = SettingsTheme.Text;
        MinimumSize = new Size(440, 320);
        ClientSize = new Size(700, 540);

        _boldFont = new Font(SettingsTheme.Body, FontStyle.Bold);
        _italicFont = new Font(SettingsTheme.Body, FontStyle.Italic);
        _codeFont = new Font("Cascadia Mono", 9f, FontStyle.Regular);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 104,
            Padding = new Padding(26, 20, 26, 12),
            BackColor = SettingsTheme.Window,
        };
        var icon = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Left,
            Width = 42,
            Font = SettingsTheme.Icon,
            ForeColor = SettingsTheme.Accent,
            Text = FluentIcons.Update,
            TextAlign = ContentAlignment.TopCenter,
            AccessibleName = "Atualização disponível",
        };
        var headerText = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = SettingsTheme.Window,
        };
        var title = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 28,
            Font = SettingsTheme.Section,
            ForeColor = SettingsTheme.Text,
            Text = $"InfoTech {FormatVersion(release.Version)} está disponível",
        };
        var subtitle = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Font = SettingsTheme.Body,
            ForeColor = SettingsTheme.SubText,
            Text = "Confira as novidades antes de baixar. As notas completas permanecem disponíveis para rolagem.",
        };
        headerText.Controls.Add(subtitle);
        headerText.Controls.Add(title);
        header.Controls.Add(icon);
        header.Controls.Add(headerText);

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 66,
            Padding = new Padding(16),
            BackColor = SettingsTheme.Window,
        };
        var separator = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1,
            BackColor = SettingsTheme.CardBorder,
        };
        var secondary = UpdatePromptDialog.CreateButton("Agora não", false);
        secondary.DialogResult = DialogResult.Cancel;
        secondary.Dock = DockStyle.Right;
        secondary.AccessibleName = "Agora não";
        secondary.AccessibleDescription = "Fecha as notas da atualização sem iniciar o download.";
        footer.Controls.Add(secondary);

        var primary = UpdatePromptDialog.CreateButton(primaryText, true);
        primary.DialogResult = DialogResult.OK;
        primary.Dock = DockStyle.Right;
        primary.Margin = new Padding(0, 0, 8, 0);
        primary.AccessibleName = primaryText;
        primary.AccessibleDescription = "Confirma a ação de atualização exibida no botão.";
        footer.Controls.Add(primary);
        footer.Controls.Add(separator);

        var notesContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(26, 0, 26, 14),
            BackColor = SettingsTheme.Window,
        };
        var notes = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            DetectUrls = false,
            HideSelection = false,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            WordWrap = true,
            BackColor = SettingsTheme.Card,
            ForeColor = SettingsTheme.Text,
            Font = SettingsTheme.Body,
            AccessibleName = "Novidades da atualização",
            AccessibleDescription = "Notas completas da Release em Markdown. Use as setas, Page Down ou a barra de rolagem para ler.",
        };
        RenderNotes(notes, release.Notes);
        notesContainer.Controls.Add(notes);

        Controls.Add(notesContainer);
        Controls.Add(footer);
        Controls.Add(header);
        AcceptButton = primary;
        CancelButton = secondary;
    }

    public static bool Confirm(IWin32Window? owner, UpdateRelease release, string primaryText)
    {
        PrepareTheme(owner);
        using var dialog = new UpdateAvailableDialog(release, primaryText);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = SettingsTheme.IsDark ? 1 : 0;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Rectangle area = Screen.FromControl(this).WorkingArea;
        Size maximum = new(Math.Max(440, area.Width - 32), Math.Max(320, area.Height - 32));
        MaximumSize = maximum;
        Size = new Size(Math.Min(Width, maximum.Width), Math.Min(Height, maximum.Height));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _boldFont.Dispose();
            _italicFont.Dispose();
            _codeFont.Dispose();
        }

        base.Dispose(disposing);
    }

    private void RenderNotes(RichTextBox notes, string markdown)
    {
        notes.SuspendLayout();
        foreach (ReleaseNotesBlock block in ReleaseNotesMarkdown.Parse(markdown))
        {
            switch (block.Style)
            {
                case ReleaseNotesBlockStyle.Spacer:
                    notes.AppendText(Environment.NewLine);
                    continue;
                case ReleaseNotesBlockStyle.Separator:
                    Append(notes, new string('─', 36), SettingsTheme.Caption, SettingsTheme.CardBorder);
                    notes.AppendText(Environment.NewLine);
                    continue;
            }

            if (block.Prefix.Length > 0)
            {
                Append(notes, block.Prefix, SettingsTheme.Body, SettingsTheme.Accent);
            }

            foreach (ReleaseNotesRun run in block.Runs)
            {
                Font font = run.Style switch
                {
                    ReleaseNotesRunStyle.Bold => _boldFont,
                    ReleaseNotesRunStyle.Italic => _italicFont,
                    ReleaseNotesRunStyle.Code => _codeFont,
                    _ when block.Style == ReleaseNotesBlockStyle.Heading => SettingsTheme.Section,
                    _ => SettingsTheme.Body,
                };
                Color color = run.Style == ReleaseNotesRunStyle.Code ? SettingsTheme.Accent : SettingsTheme.Text;
                Append(notes, run.Text, font, color);
            }

            notes.AppendText(Environment.NewLine);
            if (block.Style == ReleaseNotesBlockStyle.Heading)
            {
                notes.AppendText(Environment.NewLine);
            }
        }

        notes.SelectionStart = 0;
        notes.SelectionLength = 0;
        notes.ResumeLayout();
    }

    private static void Append(RichTextBox notes, string text, Font font, Color color)
    {
        notes.SelectionStart = notes.TextLength;
        notes.SelectionLength = 0;
        notes.SelectionFont = font;
        notes.SelectionColor = color;
        notes.AppendText(text);
    }

    private static void PrepareTheme(IWin32Window? owner)
    {
        if (owner is not SettingsForm)
        {
            SettingsTheme.Apply(SettingsTheme.SystemUsesDarkTheme());
        }
    }

    private static string FormatVersion(Version version) => $"{version.Major}.{version.Minor}.{version.Build}";
}
