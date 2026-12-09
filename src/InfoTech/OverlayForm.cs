using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using InfoTech.Alerts;
using InfoTech.History;
using InfoTech.Native;
using InfoTech.Rendering;
using InfoTech.Runtime;
using InfoTech.Sensors;
using InfoTech.Settings;
using InfoTech.Ui;

namespace InfoTech;

/// <summary>
/// Widget flutuante: sem borda, acima dos outros apps, arrastável. O conteúdo é desenhado pelo
/// <see cref="WidgetRenderer"/> direto no formulário e só é redesenhado quando algo exibido mudou (D-10).
/// Recarrega o settings.json quando a janela de configurações grava (RF-16).
/// </summary>
internal sealed class OverlayForm : Form
{
    /// <summary>Título (invisível) usado para a segunda cópia do app encontrar o widget.</summary>
    // Único o bastante para não confundir com outra janela (ex.: uma pasta do Explorer chamada "infotech").
    public const string WindowTitle = "InfoTech — widget";

    // Depois de gravar o próprio settings.json, adia a recarga para juntar os avisos do watcher.
    // Adiar, em vez de ignorar, garante que uma gravação da janela de configurações nesse intervalo não se perca.
    private const int OwnWriteGraceMs = 1500;

    private readonly SnapshotPollingService _sensors;
    private readonly WidgetRenderer _renderer = new();
    private readonly SettingsWatcher _watcher;
    private readonly TemperatureAlertMonitor _temperatureAlerts = new();
    private readonly MetricHistoryBuffer _history;
    private readonly Timer _deferredReloadTimer;
    private readonly object _snapshotLock = new();
    private readonly Action _applyLatestSnapshot;
    private readonly WidgetVisibilityState _visibility = new();
    private readonly NativeMethods.WinEventProc _foregroundChanged;
    private readonly NativeMethods.WinEventProc _foregroundWindowMoved;
    private readonly NativeMethods.LowLevelMouseProc _mouseButtonPressed;
    private readonly GlobalShortcutRegistration _globalShortcut = new();

    private AppSettings _settings;
    private SensorSnapshot _latestSnapshot;
    private nint _foregroundHook;
    private nint _foregroundWindowMovedHook;
    private nint _menuForegroundHook;
    private nint _menuMouseHook;
    private long _deferReloadUntil;
    private bool _contextMenuOpen;
    private bool _temporaryDialogOpen;
    private Action<TemperatureAlert>? _temperatureAlertSink;
    private Action? _historyDialogRequestSink;

    /// <summary>Notifica apenas o diálogo aberto de que uma amostra existente atualizou o resumo.</summary>
    public event Action<HistorySummary>? HistoryUpdated;

    public OverlayForm(AppSettings settings, SnapshotPollingService sensors)
    {
        _settings = settings;
        _sensors = sensors;
        _history = new MetricHistoryBuffer(settings.UpdateIntervalMs);
        _applyLatestSnapshot = () => ApplyLatestSnapshot(recordHistory: true);
        _foregroundChanged = OnForegroundChanged; // mantido em campo para o GC não coletar o callback
        _foregroundWindowMoved = OnForegroundWindowMoved;
        _mouseButtonPressed = OnLowLevelMouseButtonPressed;
        _deferredReloadTimer = new Timer { Interval = OwnWriteGraceMs };
        _deferredReloadTimer.Tick += OnDeferredReloadTick;

        Text = WindowTitle;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = settings.AlwaysOnTop;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.None; // a escala por DPI é feita no WidgetRenderer
        DoubleBuffered = true;

        ApplyRendererSettings();
        Location = ResolveStartLocation();
        ConfigureSensors();

        _sensors.SnapshotReady += OnSnapshotReady;
        _watcher = new SettingsWatcher(this);
        _watcher.SettingsChanged += ReloadSettings;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    /// <summary>Travar posição: impede arrastar o widget; ele continua respondendo ao botão direito.</summary>
    /// <remarks>Estado vem do settings.json, não do designer: por isso não é serializado (WFO1000).</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Locked
    {
        get => _settings.Locked;
        set
        {
            if (_settings.Locked == value)
            {
                return;
            }

            _settings.Locked = value;
            SaveSettings();
        }
    }

    /// <summary>Ignorar o mouse (RF-05): o widget fica visível e o clique atravessa para o que estiver embaixo.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ClickThrough
    {
        get => _settings.IsClickThrough;
        set
        {
            if (_settings.IsClickThrough == value)
            {
                return;
            }

            _settings.ClickThrough = value;
            ApplyWindowStyle();
            SaveSettings();
        }
    }

    /// <summary>Mantém o widget acima de outros apps, inclusive da barra de tarefas.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool AlwaysOnTop
    {
        get => _settings.AlwaysOnTop;
        set
        {
            if (_settings.AlwaysOnTop == value)
            {
                return;
            }

            _settings.AlwaysOnTop = value;
            ApplyTopMost();
            SaveSettings();
        }
    }

    /// <summary>Mostra o widget (se estiver oculto) e o coloca acima dos outros apps. Nunca esconde.</summary>
    public void ShowWidget()
    {
        if (!_settings.HasEnabledMetrics() && !RestoreLastVisibleDisplayProfile())
        {
            return;
        }

        _visibility.RestoreMetrics();
        if (!Visible)
        {
            Visible = true;
        }

        BringToTopMost();
    }

    /// <summary>Oculta o widget por decisão explícita do usuário, sem alterar o perfil ativo.</summary>
    public void HideWidget()
    {
        _visibility.ResetAutomaticReasons();
        Hide();
    }

    /// <summary>Aplica um perfil visual e preserva a posição atual do widget.</summary>
    public bool SelectDisplayProfile(string name)
    {
        // A troca pelo menu é uma mudança de conteúdo, não de lugar. Captura o ponto atual antes
        // de aplicar o perfil, para o widget nunca "saltar" para a posição salva em outro perfil.
        Point currentLocation = Location;
        if (!_settings.SelectDisplayProfile(name))
        {
            return false;
        }

        _settings.WindowX = currentLocation.X;
        _settings.WindowY = currentLocation.Y;
        CaptureCurrentPosition(snapToCorner: false);
        ApplyRendererSettings();
        ApplyWindowStyle();
        ConfigureSensors();
        ApplyLatestSnapshot();
        SaveSettings();
        if (_settings.HasEnabledMetrics())
        {
            _visibility.RestoreMetrics();
            if (!Visible)
            {
                Visible = true;
            }
        }
        else
        {
            HideForNoMetrics();
        }

        return true;
    }

    /// <summary>Recebe a ação que mostra o alerta nativo da bandeja; não cria outro canal entre processos.</summary>
    public void SetTemperatureAlertSink(Action<TemperatureAlert>? sink) => _temperatureAlertSink = sink;

    /// <summary>Recebe o pedido pontual da aba de Configurações para abrir o resumo no processo do widget.</summary>
    public void SetHistoryDialogRequestSink(Action? sink) => _historyDialogRequestSink = sink;

    /// <summary>Cria o resumo efêmero para o diálogo da bandeja, sem gravar ou consultar sensores.</summary>
    public HistorySummary CreateHistorySummary() => _history.CreateSummary();

    /// <summary>Tema salvo para o diálogo temporário acompanhar a preferência da janela de Configurações.</summary>
    public string SettingsWindowTheme => _settings.SettingsWindowTheme;
    public string AppearanceTheme => _settings.Theme;
    public string AppearanceLayout => _settings.Layout;
    public double AppearanceOpacity => _settings.Opacity;

    /// <summary>Altera rapidamente uma preferência visual e passa o perfil atual para Personalizado.</summary>
    public void UpdateAppearance(Action<AppSettings> update)
    {
        update(_settings);
        _settings.ActivateCustomDisplayProfile();
        ApplyRendererSettings();
        ApplyWindowStyle();
        SaveSettings();
    }

    /// <summary>
    /// Suspende temporariamente o reforço de janela no topo enquanto um diálogo do widget precisa receber foco.
    /// </summary>
    public void SetTemporaryDialogOpen(bool open)
    {
        _temporaryDialogOpen = open;
        if (!open)
        {
            BringToTopMost();
        }
    }

    /// <summary>Evita que o reforço de "sempre visível" cubra o menu de contexto do próprio app.</summary>
    public void SetContextMenuOpen(bool open)
    {
        _contextMenuOpen = open;
        if (open)
        {
            // Mesmo com "Sempre visível" desligado, observa temporariamente a troca para outro app.
            // Menus de janelas sem ativação podem permanecer abertos sem esse aviso.
            if (_foregroundHook == 0 && _menuForegroundHook == 0)
            {
                _menuForegroundHook = NativeMethods.SetWinEventHook(
                    NativeMethods.EVENT_SYSTEM_FOREGROUND,
                    NativeMethods.EVENT_SYSTEM_FOREGROUND,
                    0,
                    _foregroundChanged,
                    0,
                    0,
                    NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS);
            }

            if (_menuMouseHook == 0)
            {
                _menuMouseHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _mouseButtonPressed, 0, 0);
            }
        }
        else
        {
            RemoveMenuForegroundHook();
            RemoveMenuMouseHook();
            BringToTopMost();
        }
    }

    /// <summary>Não rouba o foco do app que o usuário está usando.</summary>
    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // Fora do Alt+Tab e sem ativar ao clicar.
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        int corner = NativeMethods.DWMWCP_ROUND;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

        ApplyWindowStyle();
        ApplyTopMost();
        ConfigureGlobalShortcut();

        if (!_settings.HasEnabledMetrics())
        {
            BeginInvoke(HideForNoMetrics);
        }

        // Aceita o pedido "mostrar o widget" mesmo vindo de um processo sem administrador.
        NativeMethods.ChangeWindowMessageFilterEx(Handle, Program.ShowWidgetMessage, NativeMethods.MSGFLT_ALLOW, 0);
        NativeMethods.ChangeWindowMessageFilterEx(Handle, Program.ShowHistoryMessage, NativeMethods.MSGFLT_ALLOW, 0);
    }

    protected override void WndProc(ref Message m)
    {
        if (_globalShortcut.IsHotKeyMessage(m))
        {
            if (Visible) HideWidget(); else ShowWidget();
            return;
        }

        if (Program.ShowWidgetMessage != 0 && m.Msg == (int)Program.ShowWidgetMessage)
        {
            ShowWidget();
            return;
        }

        if (Program.ShowHistoryMessage != 0 && m.Msg == (int)Program.ShowHistoryMessage)
        {
            _historyDialogRequestSink?.Invoke();
            return;
        }

        // O usuário trocou o tema do Windows: com o tema "conforme o sistema", redesenha nas cores novas.
        if (m.Msg == NativeMethods.WM_SETTINGCHANGE
            && _settings.Theme == "system"
            && m.LParam != 0
            && System.Runtime.InteropServices.Marshal.PtrToStringUni(m.LParam) == WindowsTheme.ChangeNotification)
        {
            ApplyRendererSettings();
        }

        base.WndProc(ref m);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);

        // Regra 8: oculto, não lê sensores.
        if (Visible)
        {
            ConfigureEffectiveInterval();
            _sensors.Start();

            // Ao aparecer, reaplica "ignorar o mouse" e opacidade: o Windows Forms pode recalcular os
            // estilos da janela quando ela é exibida.
            ApplyWindowStyle();
            BringToTopMost();
        }
        else
        {
            ConfigureEffectiveInterval();
            _sensors.Stop();
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplyRendererSettings();
        RestoreSmartPositionAfterDisplayChange();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButtons.Right)
        {
            // Se o mesmo menu estiver aberto pela bandeja, fecha-o antes de o WinForms abri-lo neste ponto.
            // ContextMenuStrip é uma instância compartilhada e só pode estar visível em um lugar por vez.
            ContextMenuStrip?.Close();
            return;
        }

        if (e.Button == MouseButtons.Left && !_settings.Locked)
        {
            // Entrega o arraste ao Windows como se fosse a barra de título. Retorna ao soltar o mouse.
            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, NativeMethods.HTCAPTION, 0);
            SavePosition();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        _renderer.Paint(e.Graphics, Point.Empty);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _sensors.SnapshotReady -= OnSnapshotReady;
        _sensors.Stop();
        _watcher.SettingsChanged -= ReloadSettings;
        RemoveForegroundHook();
        RemoveForegroundWindowMovedHook();
        RemoveMenuForegroundHook();
        RemoveMenuMouseHook();
        SavePosition();
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _watcher.Dispose();
            _deferredReloadTimer.Dispose();
            _renderer.Dispose();
            _history.Clear();
            _globalShortcut.Dispose();
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        }

        RemoveForegroundHook();
        RemoveForegroundWindowMovedHook();
        RemoveMenuForegroundHook();
        RemoveMenuMouseHook();
        base.Dispose(disposing);
    }

    /// <summary>Configurações mudaram no disco (gravadas pela janela de personalização).</summary>
    private void ReloadSettings()
    {
        long remainingDelay = _deferReloadUntil - Environment.TickCount64;
        if (remainingDelay > 0)
        {
            _deferredReloadTimer.Stop();
            _deferredReloadTimer.Interval = (int)Math.Min(remainingDelay, OwnWriteGraceMs);
            _deferredReloadTimer.Start();
            return;
        }

        // Arquivo incompleto ou com erro (ex.: editado à mão, ou lido no meio de uma gravação): mantém as
        // configurações atuais em vez de voltar aos padrões; a próxima gravação válida será aplicada.
        if (!SettingsStore.TryLoad(out AppSettings loaded))
        {
            return;
        }

        bool profileChanged = !string.Equals(loaded.ActiveDisplayProfile, _settings.ActiveDisplayProfile, StringComparison.Ordinal);
        bool importedSettings = !string.Equals(loaded.ImportToken, _settings.ImportToken, StringComparison.Ordinal);
        bool smartPositioningChanged = loaded.SmartPositioningEnabled != _settings.SmartPositioningEnabled;
        bool positionContextChanged = false;
        // A posição pertence ao widget, exceto quando a troca de perfil pediu explicitamente a
        // posição armazenada no novo perfil.
        if (!profileChanged && !importedSettings)
        {
            loaded.WindowX = Left;
            loaded.WindowY = Top;
        }
        _settings = loaded;
        if (!profileChanged && !importedSettings)
        {
            positionContextChanged = CaptureCurrentPosition(snapToCorner: false);
        }
        ConfigureGlobalShortcut();
        _history.ConfigureInterval(_settings.UpdateIntervalMs);

        if (!_settings.HasEnabledMetrics())
        {
            HideForNoMetrics();
            return;
        }

        ApplyRendererSettings();
        if (profileChanged || importedSettings)
        {
            Location = ResolveStartLocation();
        }
        else if (smartPositioningChanged && _settings.SmartPositioningEnabled)
        {
            // Ao ativar o recurso, corrige uma posição antiga que pudesse estar encostada ou fora da borda.
            Location = ResolveStartLocation();
        }
        ApplyWindowStyle();
        ApplyTopMost();
        ConfigureSensors();
        ConfigureEffectiveInterval();
        ApplyLatestSnapshot();
        if (_visibility.IsHiddenForNoMetrics)
        {
            _visibility.RestoreMetrics();
            Visible = true;
        }

        if (!_settings.FocusModeEnabled && _visibility.IsHiddenForFocusMode)
        {
            _visibility.RestoreFocusMode();
            Visible = true;
        }

        if (positionContextChanged)
        {
            SaveSettings();
        }
    }

    /// <summary>Reconfigura o desenho (métricas, tema, fonte, layout) e ajusta o tamanho da janela.</summary>
    private void ApplyRendererSettings()
    {
        _renderer.Configure(_settings, DeviceDpi);
        BackColor = _renderer.BackgroundColor;
        ClientSize = _renderer.Size;

        // Os valores voltam para "—" ao reconfigurar; reaplica a última leitura.
        SensorSnapshot snapshot;
        lock (_snapshotLock)
        {
            snapshot = _latestSnapshot;
        }

        _renderer.Update(snapshot);
        Invalidate();
    }

    private void ConfigureGlobalShortcut()
    {
        if (IsHandleCreated)
        {
            _globalShortcut.Configure(Handle, _settings.GlobalShortcutEnabled, _settings.GlobalShortcut);
        }
    }

    private void ConfigureSensors()
    {
        // Só liga os leitores caros (GPU, LibreHardwareMonitor) se o widget for exibir esses valores.
        // Temperatura da CPU só com administrador: sem ele a leitura é impossível e a parte de CPU da
        // LibreHardwareMonitor custaria ~20 MB à toa (medido em 28/11/2026). O valor aparece como "—".
        _sensors.Configure(
            gpuUsage: _renderer.Shows(MetricSource.GpuUsage),
            cpuTemperature: _renderer.Shows(MetricSource.CpuTemp) && Program.IsElevated,
            gpuTemperature: _renderer.Shows(MetricSource.GpuTemp));
    }

    /// <summary>Chamado na thread de fundo do ciclo de snapshots.</summary>
    private void OnSnapshotReady(SensorSnapshot snapshot)
    {
        lock (_snapshotLock)
        {
            _latestSnapshot = snapshot;
        }

        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        try
        {
            // Regra 2: os controles só são tocados na thread da UI.
            BeginInvoke(_applyLatestSnapshot);
        }
        catch (InvalidOperationException)
        {
            // A janela fechou entre a verificação e a chamada.
        }
    }

    private void ApplyLatestSnapshot(bool recordHistory = false)
    {
        SensorSnapshot snapshot;
        lock (_snapshotLock)
        {
            snapshot = _latestSnapshot;
        }

        // Regra 6: só redesenha quando algo exibido mudou.
        if (_renderer.Update(snapshot))
        {
            Invalidate();
        }

        if (_temperatureAlerts.Evaluate(snapshot, _settings.Alerts) is TemperatureAlert alert)
        {
            _temperatureAlertSink?.Invoke(alert);
        }

        if (recordHistory)
        {
            // A amostra já veio do runtime; registrar o struct não gera polling, I/O ou alocação.
            _history.Add(snapshot);
            // Só percorre o buffer quando o diálogo temporário está inscrito; não há trabalho extra em repouso.
            Action<HistorySummary>? historyUpdated = HistoryUpdated;
            if (historyUpdated is not null)
            {
                historyUpdated(_history.CreateSummary());
            }
        }

        // Reforço barato (uma chamada por segundo) para casos em que nenhum app novo vem para frente,
        // como a barra de tarefas se reerguendo ao passar o mouse.
        BringToTopMost();
    }

    private Point ResolveStartLocation()
    {
        if (_settings.SmartPositioningEnabled
            && _settings.PositionRelativeX is double relativeX
            && _settings.PositionRelativeY is double relativeY)
        {
            Screen target = FindSavedPositionScreen();
            if (WidgetPositioning.IsValidAnchor(_settings.PositionAnchor))
            {
                return WidgetPositioning.GetCornerLocation(target.Bounds, Size, _settings.PositionAnchor!);
            }

            return WidgetPositioning.GetRelativeLocation(target.Bounds, Size, relativeX, relativeY);
        }

        // RF-04: só usa a posição salva se ela ainda estiver em algum monitor conectado.
        // Usa a área total (Bounds), não a WorkingArea: o widget pode ficar sobre a barra de tarefas.
        if (_settings.WindowX is int savedX && _settings.WindowY is int savedY)
        {
            var saved = new Rectangle(savedX, savedY, Width, Height);
            foreach (Screen screen in Screen.AllScreens)
            {
                if (screen.Bounds.IntersectsWith(saved))
                {
                    return saved.Location;
                }
            }
        }

        Rectangle area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        return WidgetPositioning.GetDefaultLocation(area, Size);
    }

    private void SavePosition()
    {
        if (!CaptureCurrentPosition(snapToCorner: true))
        {
            return;
        }

        SaveSettings();
    }

    /// <summary>Registra posição absoluta para compatibilidade e contexto relativo para o modo inteligente.</summary>
    private bool CaptureCurrentPosition(bool snapToCorner)
    {
        Point location = Location;
        Screen screen = Screen.FromPoint(new Point(location.X + Width / 2, location.Y + Height / 2));
        string? anchor = null;
        if (_settings.SmartPositioningEnabled)
        {
            Point clamped = WidgetPositioning.ClampToVisibleArea(screen.Bounds, Size, location);
            if (snapToCorner && clamped != location)
            {
                Location = clamped;
                location = clamped;
            }

            if (WidgetPositioning.TrySnapToCorner(screen.Bounds, Size, location, out Point snapped, out string? snappedAnchor))
            {
                if (snapToCorner && snapped != location)
                {
                    Location = snapped;
                    location = snapped;
                }

                // Fora do término de um arraste, só preserva uma âncora que já está exatamente aplicada;
                // não transforma uma posição livre apenas próxima ao canto em encaixe posterior.
                if (snapToCorner || location == snapped)
                {
                    anchor = snappedAnchor;
                }
            }
        }

        (double relativeX, double relativeY) = WidgetPositioning.GetRelativePosition(screen.Bounds, Size, location);
        bool changed = _settings.WindowX != location.X
            || _settings.WindowY != location.Y
            || !string.Equals(_settings.PositionMonitorDeviceName, screen.DeviceName, StringComparison.Ordinal)
            || _settings.PositionRelativeX != relativeX
            || _settings.PositionRelativeY != relativeY
            || !string.Equals(_settings.PositionAnchor, anchor, StringComparison.Ordinal);

        _settings.WindowX = location.X;
        _settings.WindowY = location.Y;
        _settings.PositionMonitorDeviceName = screen.DeviceName;
        _settings.PositionRelativeX = relativeX;
        _settings.PositionRelativeY = relativeY;
        _settings.PositionAnchor = anchor;
        return changed;
    }

    private Screen FindSavedPositionScreen()
    {
        if (!string.IsNullOrEmpty(_settings.PositionMonitorDeviceName))
        {
            foreach (Screen screen in Screen.AllScreens)
            {
                if (string.Equals(screen.DeviceName, _settings.PositionMonitorDeviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return screen;
                }
            }
        }

        return Screen.PrimaryScreen ?? Screen.AllScreens[0];
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (!_settings.SmartPositioningEnabled || IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke((Action)RestoreSmartPositionAfterDisplayChange);
        }
        catch (InvalidOperationException)
        {
            // O processo encerrou entre o aviso nativo e o despacho para a UI.
        }
    }

    private void RestoreSmartPositionAfterDisplayChange()
    {
        if (!_settings.SmartPositioningEnabled || IsDisposed)
        {
            return;
        }

        Point restored = ResolveStartLocation();
        if (Location != restored)
        {
            Location = restored;
        }

        if (CaptureCurrentPosition(snapToCorner: false))
        {
            SaveSettings();
        }
    }

    private void SaveSettings()
    {
        _settings.CaptureActiveDisplayProfile();
        _deferReloadUntil = Environment.TickCount64 + OwnWriteGraceMs;
        SettingsStore.Save(_settings);
    }

    private void HideForNoMetrics()
    {
        _visibility.HideForNoMetrics();
        // Nenhuma métrica está visível: libera leitores opcionais, inclusive a LHM, antes de ocultar.
        _sensors.Configure(gpuUsage: false, cpuTemperature: false, gpuTemperature: false);
        if (Visible)
        {
            Hide();
        }
    }

    private bool RestoreLastVisibleDisplayProfile()
    {
        if (!_settings.RestoreLastVisibleDisplayProfile())
        {
            return false;
        }

        ApplyRendererSettings();
        Location = ResolveStartLocation();
        ApplyWindowStyle();
        ConfigureSensors();
        ConfigureEffectiveInterval();
        SaveSettings();
        return true;
    }

    /// <summary>Executa a recarga que foi adiada após uma gravação do próprio widget.</summary>
    private void OnDeferredReloadTick(object? sender, EventArgs e)
    {
        _deferredReloadTimer.Stop();
        ReloadSettings();
    }

    /// <summary>Aplica "ignorar o mouse" (click-through) e opacidade. Ambos exigem janela "layered".</summary>
    private void ApplyWindowStyle()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        bool clickThrough = _settings.IsClickThrough;
        byte alpha = (byte)Math.Round(Math.Clamp(_settings.Opacity, 0.2, 1.0) * 255);
        bool layered = clickThrough || alpha < 255;

        nint exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE);
        exStyle = clickThrough ? exStyle | NativeMethods.WS_EX_TRANSPARENT : exStyle & ~(nint)NativeMethods.WS_EX_TRANSPARENT;
        exStyle = layered ? exStyle | NativeMethods.WS_EX_LAYERED : exStyle & ~(nint)NativeMethods.WS_EX_LAYERED;
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, exStyle);

        if (layered)
        {
            // Uma janela "layered" sem atributos fica invisível: sempre define a opacidade.
            NativeMethods.SetLayeredWindowAttributes(Handle, 0, alpha, NativeMethods.LWA_ALPHA);
        }

        Invalidate();
    }

    private void ApplyTopMost()
    {
        TopMost = _settings.AlwaysOnTop;

        if ((_settings.AlwaysOnTop || _settings.FocusModeEnabled) && IsHandleCreated && _foregroundHook == 0)
        {
            // Quando qualquer app (ou a barra de tarefas) vem para frente, o widget volta para cima.
            _foregroundHook = NativeMethods.SetWinEventHook(
                NativeMethods.EVENT_SYSTEM_FOREGROUND,
                NativeMethods.EVENT_SYSTEM_FOREGROUND,
                0,
                _foregroundChanged,
                0,
                0,
                NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS);
            BringToTopMost();
        }
        else if (!_settings.AlwaysOnTop && !_settings.FocusModeEnabled)
        {
            RemoveForegroundHook();
        }

        if (_settings.FocusModeEnabled && IsHandleCreated && _foregroundWindowMovedHook == 0)
        {
            // A troca de janela não acontece quando o usuário pressiona F11 ou maximiza o app que já
            // está em foco. Este evento do Windows cobre essas alterações sem um timer de consulta.
            _foregroundWindowMovedHook = NativeMethods.SetWinEventHook(
                NativeMethods.EVENT_OBJECT_LOCATIONCHANGE,
                NativeMethods.EVENT_OBJECT_LOCATIONCHANGE,
                0,
                _foregroundWindowMoved,
                0,
                0,
                NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS);
        }
        else if (!_settings.FocusModeEnabled)
        {
            RemoveForegroundWindowMovedHook();
        }
    }

    private void RemoveForegroundHook()
    {
        if (_foregroundHook != 0)
        {
            NativeMethods.UnhookWinEvent(_foregroundHook);
            _foregroundHook = 0;
        }
    }

    private void RemoveForegroundWindowMovedHook()
    {
        if (_foregroundWindowMovedHook != 0)
        {
            NativeMethods.UnhookWinEvent(_foregroundWindowMovedHook);
            _foregroundWindowMovedHook = 0;
        }
    }

    private void RemoveMenuForegroundHook()
    {
        if (_menuForegroundHook != 0)
        {
            NativeMethods.UnhookWinEvent(_menuForegroundHook);
            _menuForegroundHook = 0;
        }
    }

    private void RemoveMenuMouseHook()
    {
        if (_menuMouseHook != 0)
        {
            NativeMethods.UnhookWindowsHookEx(_menuMouseHook);
            _menuMouseHook = 0;
        }
    }

    private void OnForegroundChanged(
        nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint eventThread, uint eventTime)
    {
        if (_contextMenuOpen)
        {
            try
            {
                BeginInvoke((Action)CloseContextMenuAfterFocusChange);
            }
            catch (InvalidOperationException)
            {
                // A janela encerrou entre o evento nativo e o despacho para a UI.
            }

            return;
        }

        try
        {
            BeginInvoke((Action)(() => HandleForegroundWindow(hwnd)));
        }
        catch (InvalidOperationException)
        {
            // A janela encerrou antes do despacho.
        }
    }

    private void OnForegroundWindowMoved(
        nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint eventThread, uint eventTime)
    {
        // A notificação também é emitida para elementos internos; somente a janela em primeiro plano
        // pode fazer o modo foco mudar de estado.
        if (idObject != NativeMethods.OBJID_WINDOW || hwnd == 0 || hwnd != NativeMethods.GetForegroundWindow())
        {
            return;
        }

        try
        {
            BeginInvoke((Action)(() => HandleForegroundWindow(hwnd)));
        }
        catch (InvalidOperationException)
        {
            // A janela encerrou antes do despacho.
        }
    }

    private void HandleForegroundWindow(nint hwnd)
    {
        if (_settings.FocusModeEnabled && IsFullScreenWindow(hwnd))
        {
            if (Visible)
            {
                _visibility.HideForFocusMode();
                Hide();
            }
            return;
        }

        if (_visibility.IsHiddenForFocusMode)
        {
            _visibility.RestoreFocusMode();
            if (_settings.HasEnabledMetrics()) Visible = true;
        }
        BringToTopMost();
    }

    private static bool IsFullScreenWindow(nint hwnd)
    {
        if (hwnd == 0) return false;

        // Para este modo, uma janela maximizada também merece foco: é a expectativa ao maximizar
        // qualquer aplicativo, mesmo que a moldura não ocupe cada pixel do monitor.
        if (NativeMethods.IsZoomed(hwnd)) return true;
        if (!NativeMethods.GetWindowRect(hwnd, out NativeMethods.RECT rect)) return false;
        Rectangle screen = Screen.FromHandle(hwnd).Bounds;
        const int tolerance = 2;
        return rect.Left <= screen.Left + tolerance && rect.Top <= screen.Top + tolerance
            && rect.Right >= screen.Right - tolerance && rect.Bottom >= screen.Bottom - tolerance;
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e) => ConfigureEffectiveInterval();

    private void ConfigureEffectiveInterval()
    {
        bool onBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
        _sensors.SetInterval(EconomyModePolicy.GetEffectiveInterval(_settings.UpdateIntervalMs, _settings.EconomyModeEnabled, onBattery, Visible));
    }

    private void CloseContextMenuAfterFocusChange()
    {
        if (_contextMenuOpen)
        {
            ContextMenuStrip?.Close();
        }
    }

    private nint OnLowLevelMouseButtonPressed(int code, nint wParam, nint lParam)
    {
        if (code >= 0 && _contextMenuOpen && IsMouseButtonDown((int)wParam))
        {
            NativeMethods.MSLLHOOKSTRUCT data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
            var point = new Point(data.X, data.Y);
            try
            {
                BeginInvoke((Action)(() => CloseContextMenuIfClickedOutside(point)));
            }
            catch (InvalidOperationException)
            {
                // O formulário foi fechado entre o clique global e o despacho para a UI.
            }
        }

        return NativeMethods.CallNextHookEx(_menuMouseHook, code, wParam, lParam);
    }

    private void CloseContextMenuIfClickedOutside(Point point)
    {
        if (_contextMenuOpen && !IsPointInsideContextMenu(point))
        {
            ContextMenuStrip?.Close();
        }
    }

    /// <summary>
    /// Menus filhos (como "Perfil") ficam ao lado do menu principal e, portanto, fora de seus limites.
    /// Um clique neles ainda pertence ao InfoTech e não pode ser tratado como clique externo pelo gancho global.
    /// </summary>
    private bool IsPointInsideContextMenu(Point point) =>
        ContextMenuStrip is not null && IsPointInsideDropDown(ContextMenuStrip, point);

    private static bool IsPointInsideDropDown(ToolStripDropDown dropDown, Point point)
    {
        if (dropDown.Visible && dropDown.Bounds.Contains(point))
        {
            return true;
        }

        foreach (ToolStripItem item in dropDown.Items)
        {
            if (item is ToolStripDropDownItem { DropDown.Visible: true } child &&
                IsPointInsideDropDown(child.DropDown, point))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMouseButtonDown(int message) => message is NativeMethods.WM_LBUTTONDOWN
        or NativeMethods.WM_RBUTTONDOWN
        or NativeMethods.WM_MBUTTONDOWN
        or NativeMethods.WM_XBUTTONDOWN;

    private void BringToTopMost()
    {
        if (!_settings.AlwaysOnTop || !IsHandleCreated || !Visible || _contextMenuOpen || _temporaryDialogOpen)
        {
            return;
        }

        NativeMethods.SetWindowPos(
            Handle,
            NativeMethods.HWND_TOPMOST,
            0,
            0,
            0,
            0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER);
    }
}
