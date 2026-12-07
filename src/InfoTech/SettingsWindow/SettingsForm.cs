using System;
using System.Drawing;
using System.Windows.Forms;
using InfoTech.Native;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>
/// Janela de personalização (960 × 735 px, RF-11; tamanho escolhido pelo usuário em 28/11/2026). Só existe no modo <c>--settings</c>, em processo
/// separado do widget (decisão D-07): menu lateral à esquerda e seções em cartões à direita, no estilo
/// das Configurações do Windows 11. As páginas são criadas só quando abertas pela primeira vez.
/// </summary>
internal sealed class SettingsForm : Form
{
    public const string WindowTitle = "Configurações — InfoTech";

    public const int HomeSection = 0;
    public const int MetricsSection = 1;
    public const int AppearanceSection = 2;
    public const int BehaviorSection = 3;
    public const int HistorySection = 4;
    public const int AboutSection = 5;

    private static readonly (string Glyph, string Name)[] Sections =
    [
        (FluentIcons.Home, "Início"),
        (FluentIcons.Chart, "Métricas"),
        (FluentIcons.Color, "Aparência"),
        (FluentIcons.Settings, "Comportamento"),
        (FluentIcons.Clock, "Histórico"),
        (FluentIcons.Info, "Sobre"),
    ];

    private readonly SettingsSession _session;
    private readonly NavItem[] _navItems;
    private readonly SettingsPage?[] _pages = new SettingsPage?[Sections.Length];
    private readonly Panel _content;
    private int _current = -1;

    /// <summary>Verdadeiro quando a janela fechou só para reabrir com outro tema.</summary>
    public bool RestartRequested { get; private set; }

    public int CurrentSection => _current;

    public SettingsForm(int initialSection = HomeSection)
    {
        _session = new SettingsSession(this);
        Text = WindowTitle;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        // Tamanho padrão escolhido pelo usuário: mostra uma seção inteira sem rolar na maioria dos casos.
        ClientSize = new Size(960, 735);
        MinimumSize = new Size(720, 460);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        Font = SettingsTheme.Body;
        BackColor = SettingsTheme.Window;
        Icon = AppIcon.Load(new Size(32, 32));

        _content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = SettingsTheme.Window,
        };

        var nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 290,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 12, 14, 8),
            BackColor = SettingsTheme.Window,
            TabStop = false,
        };

        nav.Controls.Add(new Label
        {
            Text = "InfoTech",
            Font = SettingsTheme.AppTitle,
            ForeColor = SettingsTheme.SubText,
            AutoSize = false,
            Size = new Size(260, 36),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(4, 0, 0, 8),
            TabStop = false,
        });

        _navItems = new NavItem[Sections.Length];
        for (int i = 0; i < Sections.Length; i++)
        {
            int index = i;
            var item = new NavItem(Sections[i].Glyph, Sections[i].Name);
            item.Click += (_, _) => Navigate(index);
            item.NavigationRequested += OnNavigationRequested;
            item.TabIndex = i;
            _navItems[i] = item;
            nav.Controls.Add(item);
        }

        Controls.Add(_content);
        Controls.Add(nav);

        _session.DisplayProfileChanged += RefreshDisplayPages;
        _session.DisplayProfileListChanged += RecreateHomePage;

        Navigate(Math.Clamp(initialSection, 0, Sections.Length - 1));
    }

    /// <summary>Fecha e pede ao <c>Program</c> para reabrir a janela no mesmo lugar, com o novo tema.</summary>
    public void RestartWithNewTheme()
    {
        _session.Flush();
        RestartRequested = true;
        Close();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        // Barra de título escura no tema escuro.
        int dark = SettingsTheme.IsDark ? 1 : 0;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Grava qualquer mudança pendente antes de o processo encerrar.
        _session.Flush();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _session.DisplayProfileChanged -= RefreshDisplayPages;
            _session.DisplayProfileListChanged -= RecreateHomePage;
            _session.Dispose();
        }

        base.Dispose(disposing);
    }

    private void RecreateProfilePages()
    {
        // As páginas mantêm controles ligados ao objeto de configuração anterior. Como o perfil é
        // escolhido em Início, recriá-las garante que Métricas e Aparência mostrem os novos valores.
        for (int index = MetricsSection; index <= BehaviorSection; index++)
        {
            _pages[index]?.Dispose();
            _pages[index] = null;
        }
    }

    private void RecreateHomePage()
    {
        // O perfil Personalizado foi criado em Métricas ou Aparência; Início será reconstruída
        // ao ser aberta para incluir o novo cartão sem descartar a página em edição.
        _pages[HomeSection]?.Dispose();
        _pages[HomeSection] = null;
    }

    internal void RefreshDisplayPages()
    {
        int current = _current;
        RecreateProfilePages();
        if (current is MetricsSection or AppearanceSection or BehaviorSection)
        {
            _current = -1;
            Navigate(current);
        }
    }

    private void Navigate(int index)
    {
        if (index == _current)
        {
            return;
        }

        _current = index;
        for (int i = 0; i < _navItems.Length; i++)
        {
            _navItems[i].Selected = i == index;
        }

        SettingsPage page = _pages[index] ??= CreatePage(index);

        _content.SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(page);
        _content.ResumeLayout();
    }

    private void OnNavigationRequested(object? sender, NavigationRequestedEventArgs e)
    {
        int next = (_current + e.Direction + Sections.Length) % Sections.Length;
        Navigate(next);
        _navItems[next].Focus();
    }

    /// <summary>Converte o nome da seção vindo da linha de comando (ex.: "--settings metricas").</summary>
    public static int ParseSection(string? name) => name?.ToLowerInvariant() switch
    {
        "metricas" or "métricas" or "metrics" => MetricsSection,
        "aparencia" or "aparência" or "appearance" => AppearanceSection,
        "comportamento" or "behavior" => BehaviorSection,
        "historico" or "histórico" or "history" => HistorySection,
        "sobre" or "about" => AboutSection,
        _ => HomeSection,
    };

    private SettingsPage CreatePage(int index) => index switch
    {
        MetricsSection => new MetricsPage(_session),
        AppearanceSection => new AppearancePage(_session),
        BehaviorSection => new BehaviorPage(_session),
        HistorySection => new HistoryPage(_session),
        AboutSection => new AboutPage(_session, Navigate),
        _ => new HomePage(_session, Navigate),
    };
}
