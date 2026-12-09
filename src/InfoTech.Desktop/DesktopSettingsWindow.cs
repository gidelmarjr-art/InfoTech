using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using InfoTech.Runtime;
using InfoTech.Settings;

namespace InfoTech;

/// <summary>Painel responsivo do host Unix; altera o mesmo JSON observado pelo widget.</summary>
internal sealed class DesktopSettingsWindow : Window
{
    private const double CardMinHeight = 78;
    private const double ActionButtonHeight = 36;
    private const double ActionButtonMinWidth = 112;
    private const double SelectionControlWidth = 180;
    private const double SidebarContentWidth = 200;
    private const double ContentHorizontalPadding = 74;
    private static readonly IBrush WindowBackground = new SolidColorBrush(Color.Parse("#202020"));
    private static readonly IBrush CardBackground = new SolidColorBrush(Color.Parse("#2B2B2B"));
    private static readonly IBrush SelectedBackground = new SolidColorBrush(Color.Parse("#363636"));
    private static readonly IBrush Accent = new SolidColorBrush(Color.Parse("#4CC2FF"));

    private readonly DesktopSettingsStore _store;
    private readonly IPlatformCapabilities _capabilities;
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray };
    private readonly ContentControl _pageHost = new();
    private readonly Dictionary<string, Button> _navigation = [];
    private readonly ScrollViewer _pageScroller;
    private AppSettings _settings;
    private string _currentPage = "home";

    public DesktopSettingsWindow(DesktopSettingsStore store, IPlatformCapabilities capabilities)
    {
        _store = store;
        _capabilities = capabilities;
        _settings = store.Load();
        Title = "Configurações — InfoTech";
        Width = 980;
        Height = 720;
        MinWidth = 680;
        MinHeight = 500;
        Background = WindowBackground;

        _status.Text = "Configuração em: " + store.FilePath;
        var root = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("236,*"),
            RowDefinitions = new RowDefinitions("*,Auto"),
            Background = WindowBackground,
        };
        var sidebar = CreateSidebar();
        Grid.SetRowSpan(sidebar, 2);
        root.Children.Add(sidebar);
        var content = new ScrollViewer
        {
            Content = _pageHost,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(36, 30, 38, 30),
        };
        _pageScroller = content;
        content.SizeChanged += (_, _) => UpdatePageWidth();
        Grid.SetColumn(content, 1);
        root.Children.Add(content);
        var statusArea = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#1B1B1B")),
            Padding = new Thickness(20, 10),
            Child = _status,
        };
        Grid.SetColumn(statusArea, 1);
        Grid.SetRow(statusArea, 1);
        root.Children.Add(statusArea);
        Content = root;
        ShowPage("home");
    }

    private Control CreateSidebar()
    {
        var panel = new StackPanel
        {
            Width = SidebarContentWidth,
            Spacing = 5,
            Margin = new Thickness(18, 24),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        panel.Children.Add(new TextBlock { Text = "InfoTech", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(8, 0, 0, 20) });
        AddNavigation(panel, "home", "Início");
        AddNavigation(panel, "metrics", "Métricas");
        AddNavigation(panel, "appearance", "Aparência");
        AddNavigation(panel, "behavior", "Comportamento");
        AddNavigation(panel, "history", "Histórico");
        AddNavigation(panel, "about", "Sobre");
        panel.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.Parse("#3C3C3C")), Margin = new Thickness(8, 18) });
        panel.Children.Add(new TextBlock { Text = "Linux e macOS\nPreferências portáveis", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray, Margin = new Thickness(8) });
        return new Border { Background = new SolidColorBrush(Color.Parse("#1B1B1B")), Child = panel };
    }

    private void AddNavigation(Panel panel, string page, string label)
    {
        var button = new Button
        {
            Content = label,
            MinWidth = SidebarContentWidth,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            Height = 42,
            Padding = new Thickness(12, 0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
        };
        button.Click += (_, _) => ShowPage(page);
        _navigation.Add(page, button);
        panel.Children.Add(button);
    }

    private void ShowPage(string page)
    {
        _currentPage = page;
        foreach ((string key, Button button) in _navigation)
        {
            bool selected = key == page;
            button.Background = selected ? SelectedBackground : Brushes.Transparent;
            button.BorderBrush = selected ? Accent : Brushes.Transparent;
            button.BorderThickness = new Thickness(selected ? 3 : 0, 0, 0, 0);
        }

        // O rodapé de status é reutilizado pelas páginas; solte o pai anterior antes de compor a próxima.
        _pageHost.Content = null;
        _pageHost.Content = page switch
        {
            "metrics" => CreateMetricsPage(),
            "appearance" => CreateAppearancePage(),
            "behavior" => CreateBehaviorPage(),
            "history" => CreateHistoryPage(),
            "about" => CreateAboutPage(),
            _ => CreateHomePage(),
        };
        UpdatePageWidth();
    }

    private Control CreateHomePage()
    {
        var panel = CreatePagePanel("Início", "Escolha um perfil pronto ou ajuste as preferências em Métricas e Aparência.");
        panel.Children.Add(CreatePreviewCard());
        panel.Children.Add(new TextBlock { Text = "Perfis de exibição", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 10, 0, 0) });
        panel.Children.Add(CreateProfileCard("Padrão", "CPU, GPU e RAM · consumo diário, sem temperaturas"));
        panel.Children.Add(CreateProfileCard("Completo", "CPU, GPU, RAM e temperaturas · leitura completa"));
        panel.Children.Add(CreateProfileCard("Compacto", "CPU e RAM · menor espaço visual"));
        panel.Children.Add(CreateProfileCard(AppSettings.CustomDisplayProfileName, "Suas métricas e preferências de exibição"));
        panel.Children.Add(new TextBlock { Text = "Ajustes rápidos", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 10, 0, 0) });
        panel.Children.Add(CreateNavigationCard("Métricas", "Escolha o que aparece e organize a ordem do widget.", "metrics"));
        panel.Children.Add(CreateNavigationCard("Aparência", "Ajuste tema, layout, cor, opacidade e tamanho do texto.", "appearance"));
        panel.Children.Add(CreateNavigationCard("Comportamento", "Controle posição, foco, atalho e economia.", "behavior"));
        panel.Children.Add(new TextBlock { Text = "Atualizações", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 10, 0, 0) });
        panel.Children.Add(CreateActionCard("Verificar atualizações", "Consulta a Release somente quando você clicar.", () => ShowUnavailableAction("Atualizações", "A consulta manual será conectada ao serviço de atualizações multiplataforma. Nenhuma verificação automática é feita.")));
        panel.Children.Add(new TextBlock { Text = "Personalizar", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 10, 0, 0) });
        panel.Children.Add(CreateNavigationCard("Histórico", "Veja o resumo leve de mínimo, máximo e média recente.", "history"));
        return panel;
    }

    private Control CreatePreviewCard()
    {
        var preview = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops { new GradientStop(Color.Parse("#1365B5"), 0), new GradientStop(Color.Parse("#7658C8"), 1) },
            },
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(24),
            Margin = new Thickness(0, 8, 0, 8),
        };
        preview.Child = new StackPanel
        {
            Spacing = 18,
            Children =
            {
                new Border
                {
                    Background = new SolidColorBrush(Color.Parse("#1E1E1E")),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(18, 10),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new TextBlock { Text = CreatePreviewText(), Foreground = Accent, FontSize = 16 },
                },
                new TextBlock { Text = "Prévia do perfil " + _settings.ActiveDisplayProfile, Foreground = Brushes.White },
            },
        };
        return preview;
    }

    private Control CreateProfileCard(string name, string description)
    {
        bool selected = string.Equals(_settings.ActiveDisplayProfile, name, StringComparison.Ordinal);
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        var details = new StackPanel { Spacing = 3 };
        details.Children.Add(new TextBlock { Text = name, FontSize = 16, FontWeight = FontWeight.SemiBold });
        details.Children.Add(new TextBlock { Text = description, Foreground = selected ? Accent : Brushes.LightGray, TextWrapping = TextWrapping.Wrap });
        Grid.SetColumn(details, 0);
        grid.Children.Add(details);
        var indicator = new TextBlock { Text = selected ? "Ativo" : "Selecionar", Foreground = selected ? Accent : Brushes.LightGray, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
        Grid.SetColumn(indicator, 1);
        grid.Children.Add(indicator);
        var button = new Button
        {
            Content = grid,
            Background = CardBackground,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 12),
            Margin = new Thickness(0, 3),
            MinHeight = CardMinHeight,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        button.Click += (_, _) =>
        {
            if (_settings.SelectDisplayProfile(name))
            {
                Save("Perfil " + name + " aplicado.");
                ShowPage("home");
            }
            else if (name == AppSettings.CustomDisplayProfileName)
            {
                _status.Text = "O perfil Personalizado será criado ao alterar métricas ou aparência.";
            }
        };
        return button;
    }

    private Control CreateNavigationCard(string title, string description, string page)
    {
        var details = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        details.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold });
        details.Children.Add(new TextBlock { Text = description, Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap });
        var button = new Button
        {
            Content = details,
            Background = CardBackground,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 12),
            MinHeight = CardMinHeight,
            Margin = new Thickness(0, 3),
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        button.Click += (_, _) => ShowPage(page);
        return button;
    }

    private Control CreateActionCard(string title, string description, Action action)
    {
        var details = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        details.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold });
        details.Children.Add(new TextBlock { Text = description, Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap });
        var button = new Button
        {
            Content = details,
            Background = CardBackground,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 12),
            MinHeight = CardMinHeight,
            Margin = new Thickness(0, 3),
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        button.Click += (_, _) => action();
        return button;
    }

    private Control CreateMetricsPage()
    {
        var panel = CreatePagePanel("Métricas", "Todas as opções permanecem disponíveis. Ao editar uma delas, o perfil passa a ser Personalizado.");
        panel.Children.Add(CreateInfoCard("Perfil atual", _settings.ActiveDisplayProfile == AppSettings.CustomDisplayProfileName ? "Suas escolhas são salvas em Personalizado." : "Você pode ajustar qualquer métrica sem perder as opções."));
        foreach (MetricSetting metric in _settings.Metrics)
        {
            panel.Children.Add(CreateMetricCard(metric));
        }
        MetricSetting? ram = _settings.Metrics.Find(metric => metric.Id == MetricIds.RamUsage);
        if (ram is not null)
        {
            var ramUnit = CreateSelectionBox(new[] { "Porcentagem", "Gigabytes" }, ram.Unit == MetricSetting.UnitGigabytes ? 1 : 0);
            ramUnit.SelectionChanged += (_, _) =>
            {
                ram.Unit = ramUnit.SelectedIndex == 1 ? MetricSetting.UnitGigabytes : MetricSetting.UnitPercent;
                _settings.ActivateCustomDisplayProfile();
                Save("Unidade da RAM atualizada. Perfil Personalizado ativo.");
            };
            panel.Children.Add(CreateSettingCard("Unidade da RAM", "Escolha entre porcentagem de uso ou quantidade em gigabytes", ramUnit));
        }

        if (!_settings.HasEnabledMetrics())
        {
            var restore = CreateActionButton("Restaurar último perfil visível", 228);
            restore.HorizontalAlignment = HorizontalAlignment.Left;
            restore.Click += (_, _) =>
            {
                if (_settings.RestoreLastVisibleDisplayProfile())
                {
                    Save("Último perfil visível restaurado.");
                    ShowPage("metrics");
                }
            };
            panel.Children.Add(CreateInfoCard("Widget oculto", "Nenhuma métrica está ativa. Ao habilitar uma métrica, ou restaurar o último perfil, o widget volta a ser exibido."));
            panel.Children.Add(restore);
        }
        return panel;
    }

    private Control CreateMetricCard(MetricSetting metric)
    {
        (string title, string detail) = metric.Id switch
        {
            MetricIds.CpuUsage => ("Uso da CPU", "Porcentagem de uso do processador"),
            MetricIds.CpuTemp => ("Temperatura da CPU", "Disponível quando os sensores Linux forem habilitados"),
            MetricIds.GpuUsage => ("Uso da GPU", "Motor gráfico mais ocupado"),
            MetricIds.GpuTemp => ("Temperatura da GPU", "Disponível quando os sensores Linux forem habilitados"),
            MetricIds.RamUsage => ("Uso da RAM", "Memória física em uso"),
            _ => (metric.Id, "Métrica configurável"),
        };
        var check = new CheckBox { IsChecked = metric.Enabled, VerticalAlignment = VerticalAlignment.Center, Content = metric.Enabled ? "Ativada" : "Desativada" };
        check.IsCheckedChanged += (_, _) =>
        {
            metric.Enabled = check.IsChecked == true;
            _settings.ActivateCustomDisplayProfile();
            Save("Métrica atualizada. Perfil Personalizado ativo.");
            check.Content = metric.Enabled ? "Ativada" : "Desativada";
        };
        var order = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 8, 0) };
        var moveUp = CreateActionButton("Subir", 68);
        moveUp.Height = 32;
        moveUp.IsEnabled = _settings.Metrics.IndexOf(metric) > 0;
        moveUp.Click += (_, _) => MoveMetric(metric, -1);
        var moveDown = CreateActionButton("Descer", 76);
        moveDown.Height = 32;
        moveDown.IsEnabled = _settings.Metrics.IndexOf(metric) < _settings.Metrics.Count - 1;
        moveDown.Click += (_, _) => MoveMetric(metric, 1);
        order.Children.Add(moveUp);
        order.Children.Add(moveDown);
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Children = { order, check } };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var details = new StackPanel { Spacing = 3 };
        details.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold });
        details.Children.Add(new TextBlock { Text = detail, Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap });
        Grid.SetColumn(details, 0);
        grid.Children.Add(details);
        Grid.SetColumn(controls, 1);
        grid.Children.Add(controls);
        return CreateCard(grid, 14);
    }

    private void MoveMetric(MetricSetting metric, int direction)
    {
        int index = _settings.Metrics.IndexOf(metric);
        int target = index + direction;
        if (index < 0 || target < 0 || target >= _settings.Metrics.Count)
        {
            return;
        }

        (_settings.Metrics[index], _settings.Metrics[target]) = (_settings.Metrics[target], _settings.Metrics[index]);
        _settings.ActivateCustomDisplayProfile();
        Save("Ordem das métricas atualizada. Perfil Personalizado ativo.");
        ShowPage("metrics");
    }

    private Control CreateAppearancePage()
    {
        var panel = CreatePagePanel("Aparência", "Personalize a apresentação do widget sem aumentar seu custo de execução.");
        var theme = CreateSelectionBox(new[] { "Conforme o sistema", "Escuro", "Claro" }, _settings.Theme switch { "light" => 2, "dark" => 1, _ => 0 });
        theme.SelectionChanged += (_, _) =>
        {
            _settings.Theme = theme.SelectedIndex switch { 2 => "light", 1 => "dark", _ => "system" };
            _settings.ActivateCustomDisplayProfile();
            Save("Tema atualizado. Perfil Personalizado ativo.");
        };
        panel.Children.Add(CreateSettingCard("Tema", "Fundo escuro ou claro do widget", theme));
        var layout = CreateSelectionBox(new[] { "Horizontal", "Vertical" }, _settings.Layout == "vertical" ? 1 : 0);
        layout.SelectionChanged += (_, _) =>
        {
            _settings.Layout = layout.SelectedIndex == 1 ? "vertical" : "horizontal";
            _settings.ActivateCustomDisplayProfile();
            Save("Layout atualizado. Perfil Personalizado ativo.");
        };
        panel.Children.Add(CreateSettingCard("Layout", "Métricas lado a lado ou uma abaixo da outra", layout));
        var opacity = new Slider { Minimum = 20, Maximum = 100, Value = _settings.Opacity * 100, MinWidth = SelectionControlWidth };
        var opacityValue = new TextBlock { Text = ((int)(_settings.Opacity * 100)).ToString() + "%", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        opacity.ValueChanged += (_, eventArgs) =>
        {
            _settings.Opacity = eventArgs.NewValue / 100;
            opacityValue.Text = ((int)eventArgs.NewValue).ToString() + "%";
            _settings.ActivateCustomDisplayProfile();
            Save("Opacidade atualizada. Perfil Personalizado ativo.");
        };
        var opacityControl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { opacity, opacityValue } };
        panel.Children.Add(CreateSettingCard("Opacidade", "Transparência do fundo do widget", opacityControl));
        var scale = new Slider { Minimum = 80, Maximum = 150, Value = _settings.FontScale * 100, MinWidth = SelectionControlWidth };
        var scaleValue = new TextBlock { Text = ((int)(_settings.FontScale * 100)).ToString() + "%", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        scale.ValueChanged += (_, eventArgs) =>
        {
            _settings.FontScale = eventArgs.NewValue / 100;
            scaleValue.Text = ((int)eventArgs.NewValue).ToString() + "%";
            _settings.ActivateCustomDisplayProfile();
            Save("Tamanho do texto atualizado. Perfil Personalizado ativo.");
        };
        var scaleControl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { scale, scaleValue } };
        panel.Children.Add(CreateSettingCard("Tamanho do texto", "Escala usada pelos rótulos do widget", scaleControl));
        var colors = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        foreach (string color in new[] { "#4CC2FF", "#65C466", "#FFBA19", "#FF8A16", "#EA526F", "#AA92EA", "#F5F5F5" })
        {
            var colorButton = new Button { Background = new SolidColorBrush(Color.Parse(color)), Width = 28, Height = 28, Padding = new Thickness(0), CornerRadius = new CornerRadius(14), BorderBrush = Brushes.Transparent };
            colorButton.Click += (_, _) =>
            {
                _settings.AccentColor = color;
                _settings.ActivateCustomDisplayProfile();
                Save("Cor de destaque atualizada. Perfil Personalizado ativo.");
            };
            colors.Children.Add(colorButton);
        }
        var customColor = new TextBox { Text = _settings.AccentColor, PlaceholderText = "#RRGGBB", Width = 110, Height = ActionButtonHeight, VerticalAlignment = VerticalAlignment.Center };
        var applyColor = CreateActionButton("Aplicar", 86);
        applyColor.Margin = new Thickness(8, 0, 0, 0);
        applyColor.Click += (_, _) => ApplyCustomAccentColor(customColor);
        colors.Children.Add(customColor);
        colors.Children.Add(applyColor);
        panel.Children.Add(CreateSettingCard("Cor de destaque", "Escolha uma cor pronta ou informe uma cor hexadecimal personalizada", colors));
        var settingsTheme = CreateSelectionBox(new[] { "Conforme o sistema", "Claro", "Escuro" }, _settings.SettingsWindowTheme switch { "light" => 1, "dark" => 2, _ => 0 });
        settingsTheme.SelectionChanged += (_, _) =>
        {
            _settings.SettingsWindowTheme = settingsTheme.SelectedIndex switch { 1 => "light", 2 => "dark", _ => "system" };
            Save("Tema da janela de configurações atualizado.");
        };
        panel.Children.Add(new TextBlock { Text = "Janela de configurações", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateSettingCard("Tema desta janela", "Claro, escuro ou conforme o sistema", settingsTheme));
        return panel;
    }

    private void ApplyCustomAccentColor(TextBox input)
    {
        if (!Color.TryParse(input.Text, out Color color))
        {
            _status.Text = "Informe uma cor válida, por exemplo #4CC2FF.";
            return;
        }

        _settings.AccentColor = color.ToString();
        input.Text = _settings.AccentColor;
        _settings.ActivateCustomDisplayProfile();
        Save("Cor de destaque atualizada. Perfil Personalizado ativo.");
    }

    private Control CreateBehaviorPage()
    {
        var panel = CreatePagePanel("Comportamento", "Defina como o widget aparece e reage no ambiente de trabalho.");
        panel.Children.Add(new TextBlock { Text = "Janela", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        panel.Children.Add(CreateCapabilityToggleCard("Sempre à frente", "Mantém o widget acima de outras janelas quando o desktop permitir.", PlatformFeature.AlwaysOnTop, _settings.AlwaysOnTop, on => _settings.AlwaysOnTop = on));
        panel.Children.Add(CreateToggleCard("Travar posição", "Impede iniciar o arraste do widget sem querer.", _settings.Locked, on => _settings.Locked = on));
        panel.Children.Add(CreateCapabilityToggleCard("Fixação inteligente", "Preserva uma posição relativa ao monitor e permite encaixe nos cantos quando suportado.", PlatformFeature.SmartPositioning, _settings.SmartPositioningEnabled, on => _settings.SmartPositioningEnabled = on));
        panel.Children.Add(CreateCapabilityToggleCard("Ignorar o mouse", "Permite que o clique atravesse o widget quando o desktop suportar.", PlatformFeature.ClickThrough, _settings.IsClickThrough, on => _settings.ClickThrough = on));
        panel.Children.Add(CreateCapabilityToggleCard("Modo foco para tela cheia", "Oculta o widget em tela cheia quando houver observação nativa da janela ativa.", PlatformFeature.FocusMode, _settings.FocusModeEnabled, on => _settings.FocusModeEnabled = on));
        panel.Children.Add(CreateCapabilityToggleCard("Iniciar com o sistema", "Registra o widget no inicializador do sistema quando houver adaptador nativo.", PlatformFeature.AutoStart, _settings.StartWithWindows, on => _settings.StartWithWindows = on));
        panel.Children.Add(CreateCapabilityToggleCard("Iniciar com privilégios", "Solicita elevação na inicialização quando a plataforma oferecer um fluxo seguro.", PlatformFeature.ElevatedStart, _settings.StartElevated, on => _settings.StartElevated = on));
        panel.Children.Add(new TextBlock { Text = "Atalhos e alertas", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        PlatformCapability globalShortcut = _capabilities.Get(PlatformFeature.GlobalShortcut);
        panel.Children.Add(CreateCapabilityToggleCard("Atalho global", "Mostra ou oculta o widget fora do foco quando o desktop permitir.", PlatformFeature.GlobalShortcut, _settings.GlobalShortcutEnabled, on => _settings.GlobalShortcutEnabled = on));
        var shortcut = CreateSelectionBox(new[] { "Ctrl+Alt+I", "Ctrl+Shift+I", "Alt+Shift+I" }, ShortcutIndex(_settings.GlobalShortcut));
        shortcut.SelectionChanged += (_, _) =>
        {
            _settings.GlobalShortcut = shortcut.SelectedIndex switch { 1 => "Ctrl+Shift+I", 2 => "Alt+Shift+I", _ => "Ctrl+Alt+I" };
            Save("Atalho configurável atualizado.");
        };
        shortcut.IsEnabled = globalShortcut.IsAvailable;
        panel.Children.Add(CreateSettingCard("Combinação do atalho", "A combinação será registrada quando a integração nativa estiver disponível", shortcut));
        var temperatureUnit = CreateSelectionBox(new[] { "Celsius (°C)", "Fahrenheit (°F)" }, _settings.TemperatureUnit == "F" ? 1 : 0);
        temperatureUnit.SelectionChanged += (_, _) =>
        {
            _settings.TemperatureUnit = temperatureUnit.SelectedIndex == 1 ? "F" : "C";
            Save("Unidade de temperatura atualizada.");
        };
        panel.Children.Add(CreateSettingCard("Unidade de temperatura", "Unidade usada pelo widget e pelos alertas", temperatureUnit));
        var limit = new TextBox { Text = _settings.Alerts.TempWarnC.ToString(), Width = 90, Height = ActionButtonHeight, VerticalAlignment = VerticalAlignment.Center };
        limit.LostFocus += (_, _) => ApplyTemperatureLimit(limit);
        panel.Children.Add(CreateSettingCard("Limite de alerta", "Temperatura em °C usada para avisos quando os sensores estiverem disponíveis", limit));
        panel.Children.Add(CreateCapabilityToggleCard("Notificações de temperatura", "Exibe avisos nativos ao ultrapassar o limite, usando a mesma leitura de sensores.", PlatformFeature.TemperatureNotifications, _settings.Alerts.TemperatureNotificationsEnabled, on => _settings.Alerts.TemperatureNotificationsEnabled = on));
        panel.Children.Add(new TextBlock { Text = "Leituras", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        var interval = CreateSelectionBox(new[] { "1 segundo", "2 segundos", "3 segundos", "5 segundos" }, _settings.UpdateIntervalMs switch { 2000 => 1, 3000 => 2, 5000 => 3, _ => 0 });
        interval.SelectionChanged += (_, _) =>
        {
            _settings.UpdateIntervalMs = interval.SelectedIndex switch { 1 => 2000, 2 => 3000, 3 => 5000, _ => AppSettings.MinUpdateIntervalMs };
            Save("Intervalo atualizado.");
        };
        panel.Children.Add(CreateSettingCard("Intervalo de atualização", "Aplicado quando os sensores Linux forem habilitados", interval));
        panel.Children.Add(CreateToggleCard("Modo economia", "Preserva a preferência para reduzir leituras em bateria ou com widget oculto.", _settings.EconomyModeEnabled, on => _settings.EconomyModeEnabled = on));
        return panel;
    }

    private static int ShortcutIndex(string shortcut) => shortcut switch
    {
        "Ctrl+Shift+I" => 1,
        "Alt+Shift+I" => 2,
        _ => 0,
    };

    private void ApplyTemperatureLimit(TextBox input)
    {
        if (!int.TryParse(input.Text, out int value) || value is < 40 or > 110)
        {
            input.Text = _settings.Alerts.TempWarnC.ToString();
            _status.Text = "Informe um limite entre 40 e 110 °C.";
            return;
        }

        _settings.Alerts.TempWarnC = value;
        Save("Limite de alerta atualizado.");
    }

    private Control CreateHistoryPage()
    {
        var panel = CreatePagePanel("Histórico recente", "Resumo leve, somente em memória, das últimas leituras disponíveis.");
        var openSummary = CreateActionButton("Abrir resumo");
        openSummary.Click += (_, _) => ShowHistorySummary();
        panel.Children.Add(CreateSettingCard("Estatísticas recentes", "Mínimo, máximo e média atualizados junto com as leituras do widget", openSummary));
        panel.Children.Add(new TextBlock { Text = "Cobertura", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateInfoCard("Janela de análise", "Até 5 minutos · uma leitura a cada segundo · até 300 amostras."));
        panel.Children.Add(CreateInfoCard("Métricas incluídas", "CPU %, temperatura da CPU, GPU %, temperatura da GPU e RAM."));
        panel.Children.Add(new TextBlock { Text = "Leveza e privacidade", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateInfoCard("Somente em memória", "Não grava arquivos, não cria gráficos contínuos e é limpo ao fechar o widget."));
        panel.Children.Add(CreateInfoCard("Sem leituras duplicadas", "A tela reutiliza o snapshot do widget. CPU, RAM, GPU e temperaturas serão conectadas na Fase E; até lá, valores indisponíveis usam —."));
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,90,90,90"), Margin = new Thickness(16, 8, 16, 0) };
        AddGridText(header, "Métrica", 0, true);
        AddGridText(header, "Mínimo", 1, true);
        AddGridText(header, "Máximo", 2, true);
        AddGridText(header, "Média", 3, true);
        panel.Children.Add(header);
        foreach (string name in new[] { "Uso da CPU", "Uso da GPU", "Uso da RAM", "Temperatura da CPU", "Temperatura da GPU" })
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,90,90,90") };
            AddGridText(row, name, 0, false);
            AddGridText(row, "—", 1, false);
            AddGridText(row, "—", 2, false);
            AddGridText(row, "—", 3, false);
            panel.Children.Add(CreateCard(row, 14));
        }
        return panel;
    }

    private Control CreateAboutPage()
    {
        var panel = CreatePagePanel("Sobre", "Informações e diagnóstico do shell multiplataforma.");
        panel.Children.Add(CreateInfoCard("InfoTech 2.0", "Widget leve de CPU, GPU e RAM para Windows, Linux e macOS. Sem telemetria."));
        panel.Children.Add(new TextBlock { Text = "Atualizações", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateActionCard("Verificar atualizações", "Consulta o GitHub somente quando você clicar.", () => ShowUnavailableAction("Atualizações", "A consulta manual de atualizações será habilitada pelo serviço compartilhado. Nenhuma consulta acontece em segundo plano.")));
        panel.Children.Add(new TextBlock { Text = "Diagnóstico de sensores", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateActionCard("Leituras e ações", "Explica os pré-requisitos de cada métrica sem iniciar sensores extras.", () => ShowPage("metrics")));
        AddSensorDiagnostics(panel);
        panel.Children.Add(new TextBlock { Text = "Integração de desktop", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        AddDesktopCapabilityDiagnostics(panel);
        panel.Children.Add(new TextBlock { Text = "Arquivos", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateInfoCard("Configuração", _store.FilePath));
        panel.Children.Add(new TextBlock { Text = "Backup das configurações", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateBackupControls());
        panel.Children.Add(new TextBlock { Text = "Leveza", FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(CreateInfoCard("Processo separado", "Ao fechar, esta janela encerra por completo e não aumenta a memória do widget."));
        return panel;
    }

    private void AddSensorDiagnostics(Panel panel)
    {
        if (OperatingSystem.IsMacOS())
        {
            MacSensorAvailability availability = MacSensorProvider.GetAvailability();
            panel.Children.Add(CreateInfoCard("Uso da CPU e RAM", availability.CpuAndRam
                ? "Disponível pelas APIs nativas Mach e sysctl. O widget lê no máximo uma vez por segundo e pausa quando está oculto."
                : "As APIs nativas de CPU/RAM não responderam neste ambiente; o widget mostra — para evitar valores inventados."));
            panel.Children.Add(CreateInfoCard("Uso da GPU", "Indisponível nesta base macOS. Uma fonte nativa leve será avaliada antes de habilitar a métrica."));
            panel.Children.Add(CreateInfoCard("Temperatura da CPU", "Indisponível nesta base macOS. O InfoTech não executa powermetrics nem solicita privilégios para criar uma leitura."));
            panel.Children.Add(CreateInfoCard("Temperatura da GPU", "Indisponível nesta base macOS. O widget mantém — até haver uma fonte nativa confiável."));
            return;
        }

        LinuxSensorAvailability linuxAvailability = LinuxSensorProvider.GetAvailability();
        panel.Children.Add(CreateInfoCard("Uso da CPU e RAM", linuxAvailability.CpuAndRam
            ? "Disponível por /proc. O widget lê no máximo uma vez por segundo e pausa quando está oculto."
            : "O ambiente não expôs /proc/stat ou /proc/meminfo; o widget mostra — para evitar valores inventados."));
        panel.Children.Add(CreateInfoCard("Uso da GPU", linuxAvailability.GpuUsage
            ? "O driver expõe gpu_busy_percent em sysfs; a leitura é ativada somente com a métrica ligada."
            : "O driver atual não expôs gpu_busy_percent em sysfs. Atualize o driver ou mantenha a métrica desligada."));
        panel.Children.Add(CreateInfoCard("Temperatura da CPU", linuxAvailability.CpuTemperature
            ? "Um sensor de CPU foi encontrado em sysfs e será lido somente quando a métrica estiver ligada."
            : "Nenhum sensor de CPU reconhecido foi exposto em sysfs. A métrica permanece como —."));
        panel.Children.Add(CreateInfoCard("Temperatura da GPU", linuxAvailability.GpuTemperature
            ? "Um sensor de GPU foi encontrado em sysfs e será lido somente quando a métrica estiver ligada."
            : "Nenhum sensor de GPU foi exposto pelo driver em sysfs. A métrica permanece como —."));
    }

    private void AddDesktopCapabilityDiagnostics(Panel panel)
    {
        AddCapabilityInfo(panel, "Menu da bandeja", PlatformFeature.TrayMenu);
        AddCapabilityInfo(panel, "Sempre à frente", PlatformFeature.AlwaysOnTop);
        AddCapabilityInfo(panel, "Arrastar widget", PlatformFeature.WidgetDrag);
        AddCapabilityInfo(panel, "Atalho global", PlatformFeature.GlobalShortcut);
        AddCapabilityInfo(panel, "Ignorar o mouse", PlatformFeature.ClickThrough);
        AddCapabilityInfo(panel, "Modo foco", PlatformFeature.FocusMode);
        AddCapabilityInfo(panel, "Fixação inteligente", PlatformFeature.SmartPositioning);
        AddCapabilityInfo(panel, "Iniciar com o sistema", PlatformFeature.AutoStart);
        AddCapabilityInfo(panel, "Notificações de temperatura", PlatformFeature.TemperatureNotifications);
    }

    private void AddCapabilityInfo(Panel panel, string title, PlatformFeature feature)
    {
        PlatformCapability capability = _capabilities.Get(feature);
        panel.Children.Add(CreateInfoCard(title, (capability.IsAvailable ? "Disponível: " : "Indisponível: ") + capability.Description));
    }

    private Control CreateToggleCard(string title, string text, bool enabled, Action<bool> set)
    {
        var toggle = new CheckBox { IsChecked = enabled, Content = enabled ? "Ativado" : "Desativado", VerticalAlignment = VerticalAlignment.Center };
        toggle.IsCheckedChanged += (_, _) =>
        {
            bool value = toggle.IsChecked == true;
            set(value);
            toggle.Content = value ? "Ativado" : "Desativado";
            Save(title + " atualizado.");
        };
        return CreateSettingCard(title, text, toggle);
    }

    private Control CreateCapabilityToggleCard(string title, string text, PlatformFeature feature, bool enabled, Action<bool> set)
    {
        PlatformCapability capability = _capabilities.Get(feature);
        string detail = capability.IsAvailable ? text + " " + capability.Description : text + " Indisponível: " + capability.Description;
        var toggle = new CheckBox
        {
            IsChecked = enabled,
            IsEnabled = capability.IsAvailable,
            Content = capability.IsAvailable ? (enabled ? "Ativado" : "Desativado") : "Indisponível",
            VerticalAlignment = VerticalAlignment.Center,
        };
        toggle.IsCheckedChanged += (_, _) =>
        {
            if (!capability.IsAvailable)
            {
                return;
            }

            bool value = toggle.IsChecked == true;
            set(value);
            toggle.Content = value ? "Ativado" : "Desativado";
            Save(title + " atualizado.");
        };
        return CreateSettingCard(title, detail, toggle);
    }

    private static void AddGridText(Grid grid, string text, int column, bool bold)
    {
        var block = new TextBlock { Text = text, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal, Foreground = bold ? Brushes.White : Brushes.LightGray, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(block, column);
        grid.Children.Add(block);
    }

    private Control CreateBackupControls()
    {
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(CreateInfoCard("O que é transferido", "Perfis, métricas, aparência e intervalos. Posição, atalho global, inicialização e permissões locais nunca são incluídos."));
        var path = new TextBox { PlaceholderText = "~/InfoTech-backup.json", MinWidth = 260, Height = ActionButtonHeight };
        panel.Children.Add(CreateSettingCard("Arquivo JSON", "Informe o caminho para exportar ou importar o backup", path));
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var export = CreateActionButton("Exportar backup", 144);
        export.Click += (_, _) => SaveTransfer(path.Text, exporting: true);
        var import = CreateActionButton("Importar backup", 144);
        import.Click += (_, _) => SaveTransfer(path.Text, exporting: false);
        actions.Children.Add(export);
        actions.Children.Add(import);
        panel.Children.Add(actions);
        return panel;
    }

    private void SaveTransfer(string? path, bool exporting)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            _status.Text = "Informe o caminho do arquivo JSON.";
            return;
        }
        if (exporting)
        {
            _status.Text = _store.TryExport(path, _settings) ? "Backup portátil exportado." : "Não foi possível exportar o backup.";
            return;
        }
        if (_store.TryImport(path, _settings, out AppSettings imported))
        {
            _settings = imported;
            _status.Text = "Preferências portáveis importadas.";
            ShowPage(_currentPage);
        }
        else
        {
            _status.Text = "Não foi possível importar este backup.";
        }
    }

    private void ShowHistorySummary()
    {
        var history = new DesktopHistoryWindow(default);
        history.Show(this);
        history.Activate();
    }

    private void ShowUnavailableAction(string title, string message)
    {
        var notice = new DesktopNoticeWindow(title, message);
        notice.Show(this);
        notice.Activate();
    }

    private static Button CreateActionButton(string label, double minWidth = ActionButtonMinWidth) => new()
    {
        Content = label,
        Height = ActionButtonHeight,
        MinWidth = minWidth,
        Padding = new Thickness(14, 0),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
    };

    private static ComboBox CreateSelectionBox(IEnumerable<string> items, int selectedIndex) => new()
    {
        ItemsSource = items,
        SelectedIndex = selectedIndex,
        MinWidth = SelectionControlWidth,
        Height = ActionButtonHeight,
        VerticalContentAlignment = VerticalAlignment.Center,
    };

    private StackPanel CreatePagePanel(string title, string description)
    {
        var panel = new StackPanel { Spacing = 12, MaxWidth = 840, HorizontalAlignment = HorizontalAlignment.Stretch };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 32, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(new TextBlock { Text = description, Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        return panel;
    }

    private Control CreateInfoCard(string title, string text) => CreateCard(new StackPanel
    {
        Spacing = 4,
        Children =
        {
            new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold },
            new TextBlock { Text = text, Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap },
        },
    }, 16);

    private Control CreateSettingCard(string title, string text, Control control)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 18 };
        grid.Children.Add(new StackPanel
        {
            Spacing = 3,
            Children =
            {
                new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = text, Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap },
            },
        });
        Grid.SetColumn(control, 1);
        grid.Children.Add(control);
        return CreateCard(grid, 16);
    }

    private Control CreateCard(Control content, double padding) => new Border
    {
        Background = CardBackground,
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(padding),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Child = content,
    };

    private void UpdatePageWidth()
    {
        if (_pageHost.Content is not StackPanel page || _pageScroller.Viewport.Width <= 0)
        {
            return;
        }

        double availableWidth = Math.Max(0, _pageScroller.Viewport.Width - ContentHorizontalPadding);
        page.Width = availableWidth;

        Vector offset = _pageScroller.Offset;
        if (offset.X != 0)
        {
            _pageScroller.Offset = new Vector(0, offset.Y);
        }
    }

    private string CreatePreviewText()
    {
        var metrics = new List<string>();
        foreach (MetricSetting metric in _settings.Metrics)
        {
            if (!metric.Enabled)
            {
                continue;
            }

            metrics.Add(metric.Id switch
            {
                MetricIds.CpuUsage => "CPU  23%",
                MetricIds.CpuTemp => "54°",
                MetricIds.GpuUsage => "GPU  14%",
                MetricIds.GpuTemp => "48°",
                MetricIds.RamUsage => "RAM  57%",
                _ => string.Empty,
            });
        }

        metrics.RemoveAll(string.IsNullOrEmpty);
        if (metrics.Count == 0)
        {
            return "Widget oculto";
        }

        return string.Join(_settings.Layout == "vertical" ? "\n" : "     ", metrics);
    }

    private void Save(string message)
    {
        _settings.CaptureActiveDisplayProfile();
        _status.Text = _store.Save(_settings) ? message : "Não foi possível salvar as preferências.";
    }
}
