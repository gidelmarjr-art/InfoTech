# PROGRESSO — InfoTech

Memória compartilhada entre Claude, Codex e o usuário. **Todo agente deve ler este arquivo antes de começar e atualizá-lo ao terminar.**

## Estado atual

- Fase atual: **Fase 6 — Empacotamento**. Fases 1 a 5 concluídas (runtime definido: .NET 10; temperatura da CPU funcionando com PawnIO + administrador).
- Última fase concluída: **Fase 5 — Polimento visual**
- Branch principal: `main`

## Em andamento

Liste aqui o que cada agente está fazendo agora, para evitar que dois mexam nos mesmos arquivos.

| Agente | Branch | Tarefa | Arquivos que está editando |
|---|---|---|---|
| — | — | Nenhuma tarefa em andamento registrada | — |

## Próximos passos

1. Usuário testa "Iniciar como administrador" (confirmar o UAC uma vez e reiniciar o PC para ver o widget abrir já com a temperatura da CPU).
2. Publicar a Release v1.0.0 no GitHub com o `InfoTech-1.0.0-Setup.exe` e o `InfoTech-1.0.0-win-x64.zip` (link já usado no README).
3. Testar o `.exe` num PC sem .NET (critério de aceite da Fase 6).
4. Testes longos: 24 h sem crescimento de memória (RNF-05); efeito da leitura da NVIDIA na bateria.
5. Testar o instalador: instalação com e sem PawnIO, atualização por cima e desinstalação.

## Medições de memória

Preencher a partir da Fase 1. Use a coluna "Memória (conjunto de trabalho privado)" do Gerenciador de Tarefas → Detalhes.

| Data | Agente | Versão/branch | Situação | Memória privada | Observação |
|---|---|---|---|---|---|
| 26/11/2026 | Claude | .NET 10 (build Release, sem single-file) | (1) widget só com CPU e RAM, ~8 s após abrir | 10,6 MB | Working set total 50 MB; 17 threads; CPU média do app 0,08% em 10 s |
| 26/11/2026 | Claude | .NET 10 (build Release, sem single-file) | (1) widget só com CPU e RAM, ~40 s após abrir | 7,1 MB | Medido pelo contador WorkingSetPrivate (WMI), equivalente à coluna do Gerenciador |
| 26/11/2026 | Claude | .NET 10 (build Release, sem single-file) | `--settings` aberto (esqueleto) | 8,0 MB | Processo separado; ao fechar a janela, encerrou por completo |
| 28/11/2026 | Claude | `claude/fase-2-3` | CPU + RAM | 9,0 MB | LHM não carregada (RNF-09 confirmado) |
| 28/11/2026 | Claude | `claude/fase-2-3` | CPU + RAM + GPU % | 17,0 MB | GPU por PDH ("GPU Engine"), sem LHM; CPU do app 0,07% |
| 28/11/2026 | Claude | `claude/fase-2-3` | CPU + RAM + temperatura da GPU | 33,3 MB | LHM carregada só com GPU habilitada |
| 28/11/2026 | Claude | `claude/fase-2-3` | Tudo ligado, LHM com CPU + GPU (antes do ajuste) | 53,7 MB | Acima da meta RNF-01 (40 MB); motivou o ajuste abaixo |
| 28/11/2026 | Claude | `claude/fase-2-3` | Padrão (tudo ligado), sem administrador | 38,1 MB | Temperatura da CPU não é pedida à LHM sem admin; CPU do app 0,10% |
| 28/11/2026 | Claude | `claude/fase-2-3` (Fase 4) | Padrão, sem admin, com bandeja nova, FileSystemWatcher e gancho de "sempre visível" | 38,5 MB | Igual à medição anterior (38,1 MB): os recursos da Fase 4 não pesaram no widget |
| 28/11/2026 | Claude | `claude/fase-2-3` (logo + tema da janela) | Padrão, tudo ligado, sem admin | 38,4 MB | Leitura de 41,6 MB logo após abrir era aquecimento; estável em 38,4 MB. CPU + RAM + GPU %: 17,5 MB |
| 28/11/2026 | Claude | `claude/infotech` (D-09) | Esqueleto (CPU + RAM) em .NET 10 | 8,8–9,9 MB | `tools/RuntimeTest`; 12 threads; working set ~49 MB |
| 28/11/2026 | Claude | `claude/infotech` (D-09) | Mesmo esqueleto em .NET Framework 4.8 | 5,3–5,5 MB | 10 threads; working set ~34 MB; saída de 10 KB (o runtime já vem no Windows) |
| 28/11/2026 | Claude | `claude/infotech` (Fase 6) | `InfoTech.exe` único, sem compressão, tudo ligado | 39,4 MB | 107 MB em disco (zip de 44 MB); pronto em ~0,8 s |
| 28/11/2026 | Claude | `claude/infotech` (Fase 6) | `InfoTech.exe` único, com compressão | 81,3 MB | 49 MB em disco; descartado por dobrar a memória |
| 30/11/2026 | Claude | `claude/clique-e-temperatura` | Tudo ligado, **como administrador** (temperatura da CPU) | 51,8 MB | Acima da meta RNF-01 de 40 MB; custo da parte de CPU da LHM (já conhecido: 53,7 MB em 28/11). Sem admin: ~38 MB |

Situações a medir: (1) widget só com CPU e RAM; (2) widget com temperaturas ligadas; (3) janela de personalização aberta e depois fechada. No teste da D-09, medir o esqueleto em .NET moderno e em .NET Framework 4.8.

## Decisões tomadas

Decisões técnicas fixas estão em `docs/PROJETO.md`, seção 5. Registre aqui decisões novas, com data.

- 26/11/2026 — Stack definida: C# com .NET, Windows Forms, LibreHardwareMonitorLib.
- 26/11/2026 — Escopo ampliado: além do widget, haverá uma janela de personalização (≈ 960 × 610 px, tamanho do Explorador de Arquivos) com seções Início, Métricas, Aparência, Comportamento e Sobre (RF-11 a RF-17).
- 26/11/2026 — Estratégia de leveza adotada (D-07 a D-12): janela de personalização em processo separado (`--settings`); LHM carregada só sob demanda; widget desenhado direto no formulário; GC não concorrente e `InvariantGlobalization`; comparação .NET moderno x .NET Framework 4.8 por medição na Fase 1; `EmptyWorkingSet` só como último recurso.
- 26/11/2026 — Projeto é de uso pessoal e de portfólio do autor. Nome definitivo ainda em aberto; "Monitor de Desempenho" é provisório.
- 28/11/2026 — **Nome definitivo: InfoTech.** Projeto em `src/InfoTech`, solução `InfoTech.sln`, executável `InfoTech.exe`, configurações em `%APPDATA%\InfoTech` (o `settings.json` antigo é copiado na primeira abertura), entrada "InfoTech" em "iniciar com o Windows" (a antiga é trocada automaticamente). Entradas anteriores deste arquivo mantêm o nome antigo como histórico.
- 28/11/2026 — Tamanho padrão da janela de configurações: 960 × 735 px (escolhido pelo usuário).

- 28/11/2026 — GPU % pelos contadores "GPU Engine" do Windows (PDH, sem dependência nova). Validação (c) da seção 5 do PROJETO: os contadores bastam, a LHM não é necessária para o GPU %; custo medido em ~8 MB e CPU desprezível.
- 28/11/2026 — Temperatura da CPU só é pedida à LibreHardwareMonitor quando o app está como administrador (sem admin a leitura é impossível e a parte de CPU da LHM custava ~20 MB à toa). Sem admin o widget mostra "—".
- 28/11/2026 — Dependência adicionada com aprovação do usuário: `LibreHardwareMonitorLib` 0.9.6 (traz HidSharp, System.Management, System.IO.Ports e outras como transitivas; só carregadas sob demanda).

- 28/11/2026 — "Sempre visível" reforçado: além de `TopMost`, o widget usa `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` (sem consulta periódica) e um `SetWindowPos(HWND_TOPMOST)` por leitura, para ficar acima da barra de tarefas. Opção `alwaysOnTop` no settings.json (padrão: ligada).
- 28/11/2026 — Opacidade aplicada via `SetLayeredWindowAttributes` (mesmo mecanismo do modo travado), não por `Form.Opacity`, para as duas coisas funcionarem juntas.

- 28/11/2026 — Logo do app: quadrado arredondado azul (cor de destaque) com linha de "pulso" branca. Gerado por código (`tools/gerar-icone.ps1` → `Assets/app.ico`, 16 a 256 px), sem editor de imagem. Usado no .exe, na bandeja e na janela de configurações.
- 28/11/2026 — Tema da janela de configurações: claro, escuro ou "conforme o sistema" (padrão). Usa `Application.SetColorMode` (experimental no WinForms, WFO5001, suprimido com justificativa em `Program.cs`) para os controles nativos e uma paleta própria nos cartões. Trocar o tema recria a janela no mesmo lugar e na mesma seção, sem reiniciar o processo.

- 28/11/2026 — **D-09 decidido pelo usuário: .NET 10.** Medição: .NET Framework 4.8 gasta ~4 MB a menos no esqueleto (5,4 x 9,3 MB) e teria pacote bem menor, mas a migração exigiria reescrever partes com APIs modernas e perderia o modo escuro dos controles nativos. O .NET 10 fica como runtime definitivo; `tools/RuntimeTest` permanece como registro da medição.
- 28/11/2026 — Publicação: .exe único autocontido **sem** compressão (`tools/publicar.ps1`).
- 29/11/2026 — D-13: o instalador oferece instalar o PawnIO baixando o instalador oficial na hora (o instalador assinado dele não tem licença de redistribuição, então não é embutido). Escolha do usuário.

## Registro de trabalho

Formato: `data — agente — o que mudou — o que falta`. Entradas mais recentes no topo.

- 01/12/2026 — Codex — Fase 5 concluída: validação manual confirmada pelo usuário em duas escalas de tela, sem falhas de nitidez, dimensionamento ou comportamento visual. Critério de aceite atendido. Falta: as validações pendentes da Fase 6 e os testes prolongados de estabilidade.

- 01/12/2026 — Codex — Adicionada a primeira etapa de atualizações: item “Verificar atualizações…” na bandeja e cartão equivalente em Configurações → Sobre. `Updates/UpdateService` consulta a última Release pública do GitHub só após clique explícito, compara a tag à versão atual e informa se há atualização; não baixa nem instala arquivos e não faz polling. D-14, RF-18 e RNF-06 foram atualizados para registrar a exceção de rede manual; README ajustado. Build Release: 0 avisos, 0 erros com saída alternativa (o executável padrão está bloqueado por um processo desta sessão). Falta testar visualmente os dois pontos de entrada, o resultado com uma Release publicada e o tratamento sem conexão; medir a memória privada do widget após o teste.

- 01/12/2026 — Claude — Branch `claude/landing-page`: landing page estática do InfoTech em `site/` (HTML + CSS + JS puros, sem dependências; fontes Sora/Geist via Google Fonts) para o portfólio, seguindo o método do "Manual de Movimento" da landing do LogiDoc (entrada de 20 px com easeOut, cascata de 100 ms, título letra a letra, mola convertida em `linear()` no FAQ e na pílula do menu, faixa infinita, arquitetura ligada à rolagem, loops lentos na CTA, respeito a "reduzir movimento"). Seções: hero com área de trabalho e widget de demonstração, tecnologias, leveza (números de memória medidos), recursos, abas com prints da janela de configurações, arquitetura em dois processos, perguntas e CTA. Downloads apontam para `releases/latest` do GitHub. Não mexe no app (sem impacto em memória). Testado em 1440 px e 375 px, sem erros no console. `.claude/launch.json` serve a pasta em `http://localhost:5178` para pré-visualizar — Falta: confirmar que o repositório e a release 1.0.2 estão públicos no GitHub; publicar (ex.: GitHub Pages) e tirar o print para o card do portfólio.
- 01/12/2026 — Codex — Corrigida a sincronização concorrente do `settings.json`: a janela de configurações agora parte da versão mais recente no disco e mescla somente os campos que o usuário alterou desde o último salvamento, preservando posição e ações feitas pela bandeja. O widget não descarta mais eventos do watcher durante a própria janela de gravação: ele adia a recarga e aplica a versão final do arquivo. Build Release: 0 avisos, 0 erros com saída alternativa (o executável padrão estava bloqueado por um processo desta sessão). Falta a conferência visual no desktop do fluxo “alterar pela bandeja → alterar outra opção na janela” e da atualização feita nos 1,5 s após uma ação da bandeja.

- 30/11/2026 — Claude — Branch `claude/clique-e-temperatura`: (1) "Travar posição" e "Ignorar o mouse" separados (menu da bandeja e Comportamento): travar só impede arrastar (o botão direito no widget continua abrindo o menu); ignorar o mouse deixa o clique atravessar. Arquivos antigos sem `clickThrough` herdam o valor de `locked`, mantendo o comportamento anterior. Testado com o widget elevado: as três combinações aplicam o estilo certo. (2) Temperaturas com média móvel exponencial (peso 0,35, acompanha mudanças em 2–3 s): a CPU ficou estável em 54–56 °C enquanto o uso variava de 2% a 15%; o alerta vermelho para de piscar. (3) Robustez: o widget ignora um `settings.json` incompleto ou com erro (mantém as configurações atuais) e reaplica o estilo da janela ao aparecer. Build: 0 avisos, 0 erros. Memória com tudo ligado **como administrador** (temperatura da CPU ativa): 51,8 MB, acima da meta de 40 MB do RNF-01 (a parte de CPU da LibreHardwareMonitor custa ~20 MB; sem admin continua ~38 MB) — Falta: confirmar "ignorar o mouse" logo ao abrir com a versão final (o widget elevado da versão anterior ficou aberto); teste de bateria.

- 29/11/2026 — Claude — Correção relatada no teste do instalador: depois de instalar, a temperatura da CPU não aparecia até "Reiniciar como administrador", porque o Inno Setup abre o app como usuário comum no fim. Agora o instalador tem a opção (marcada) "Iniciar com o Windows → Como administrador", que cria a tarefa agendada durante a instalação (novo modo `InfoTech.exe --register-elevated-startup`, que só funciona elevado e remove a entrada Run) e abre o app por essa tarefa no fim, já elevado; sem essa opção, o app abre herdando a elevação do instalador. `ElevatedStartup` roda o `schtasks` direto quando já está elevado (sem novo UAC). Versão 1.0.1; `InfoTech-1.0.1-Setup.exe` gerado. Build: 0 avisos, 0 erros; modo de registro sem admin retorna 1 como esperado — Falta: o usuário testar o novo Setup.

- 29/11/2026 — Claude — Instalador (branch `claude/instalador`): Inno Setup 6.7.3 instalado via winget (com aprovação do usuário); `installer/InfoTech.iss` instala em Arquivos de Programas, cria atalhos (app e Configurações), opção de iniciar com o Windows (mesma entrada Run do app), opção de atalho na área de trabalho, fecha o widget antes de atualizar, desinstalação remove a tarefa "Iniciar como administrador" e mantém as configurações; caixinha "Instalar o driver PawnIO" (só aparece se ele não estiver instalado) que baixa o instalador oficial (link do autor verificado: 3,3 MB) e o executa (D-13). `tools/publicar.ps1` agora gera pastas com a versão no nome e também o `InfoTech-<versão>-Setup.exe` (34,5 MB). Versão do app: 1.0.0. README convertido de UTF-16 para UTF-8 (o GitHub mostrava como binário). Build e compilação do instalador sem erros — Falta: o usuário executar o Setup.exe (exige UAC) e testar instalação, PawnIO, desinstalação; Release no GitHub.

- 28/11/2026 — Claude — Fase 6 na branch `claude/fase-6`: (1) "Iniciar como administrador" em Comportamento → Inicialização, por tarefa agendada (`Settings/ElevatedStartup`, XML com início na bateria, sem tempo limite e sem instância duplicada; XML validado criando e apagando uma tarefa de teste sem elevação; com a tarefa ativa, a chave Run é removida); (2) tema do widget "Conforme o sistema", que acompanha a troca de tema do Windows em tempo real (`Ui/WindowsTheme`); (3) `README.md` completo com prints em `docs/img/`; (4) pasta antiga `src/MonitorDesempenho` removida. Build: 0 avisos, 0 erros — Falta: o usuário testar a ativação da tarefa (exige confirmar o UAC) e a troca de tema do Windows com o widget aberto; medir a memória do widget desta versão (o widget elevado da versão anterior estava aberto e bloqueou a abertura da nova); Release no GitHub com o zip; teste do .exe num PC sem .NET; teste em duas escalas de tela (Fase 5).

- 28/11/2026 — Claude — Na branch `claude/infotech`: tamanho padrão da janela de configurações 960 × 735; renomeação completa para InfoTech com migração automática das configurações e da inicialização com o Windows (testada: settings copiado, entrada Run trocada); teste de runtime D-09 (`tools/RuntimeTest`, medido nos dois runtimes); início da Fase 6 com `tools/publicar.ps1` (.exe único de 107 MB, zip de 44 MB, 39,4 MB de memória, abre em ~0,8 s). Build: 0 avisos, 0 erros — Falta: README; iniciar com o Windows já como administrador (tarefa agendada); testar o .exe num Windows sem .NET; apagar a pasta antiga `src/MonitorDesempenho` (só restam `bin`/`obj`, travados pelo widget antigo aberto).

- 28/11/2026 — Claude — Bug relatado: o widget "sumia" ao abrir pelos ícones ocultos. Causa: o clique esquerdo no ícone da bandeja alternava a visibilidade (com o widget visível, escondia). Correções: (1) clique no ícone agora só mostra o widget e o coloca no topo (`OverlayForm.ShowWidget`); (2) o item do menu virou "Ocultar widget"/"Mostrar widget" conforme o estado, sem marca de seleção; (3) abrir o app de novo (ou ele iniciar com o Windows) com o widget já rodando faz o widget reaparecer: a segunda cópia manda a mensagem registrada `MonitorDesempenho.ShowWidget` (liberada para processos sem admin via `ChangeWindowMessageFilterEx`) e encerra; (4) dica do ícone mostra "(oculto, clique para mostrar)". Também: `Ui/FluentIcons.cs` voltou a usar sequências de escape legíveis (os caracteres dos ícones tinham sido gravados crus no código). Build: 0 avisos, 0 erros — Falta: teste ponta a ponta "ocultar → abrir de novo" (bloqueado pelo widget elevado da versão anterior aberto); commit.

- 28/11/2026 — Claude — Janela de configurações: o último cartão de cada página encostava na borda de baixo ao rolar até o fim (a rolagem do `FlowLayoutPanel` ignora o `Padding` inferior). Corrigido com um espaçador de 40 px mantido sempre como último controle em `SettingsPage`. Build: 0 avisos, 0 erros. Usuário instalou o PawnIO: temperatura da CPU funcionando como administrador (70° no widget) — Falta: conferência visual da correção (uma janela de configurações elevada estava aberta e bloqueou o teste); commit desta correção.

- 28/11/2026 — Claude — Ajustes pedidos pelo usuário: (1) janela de configurações com mais respiro nas bordas (padding 40 px) e sem rolagem horizontal (a largura dos cartões sempre desconta a barra vertical); (2) tema claro/escuro/sistema da janela (`SettingsTheme` com duas paletas, barra de título escura via DWM, nova opção em Aparência → "Tema desta janela"; testado nos dois temas e trocando pela própria janela); (3) logo do app na bandeja ("ícones ocultos"), no .exe e na janela (`Ui/AppIcon`, recurso embutido). Build Release: 0 avisos, 0 erros — Falta: nenhum commit feito; temperatura da CPU segue dependendo do PawnIO.

- 28/11/2026 — Claude — Fase 4 (pedido do usuário): menu da bandeja no estilo Windows 11 (`Ui/FluentMenuRenderer`, ícones da fonte Segoe Fluent Icons em `Ui/FluentIcons`, cantos arredondados via DWM; novo item "Sempre visível"). Janela de configurações funcional: `SettingsWindow/` com menu lateral (`NavItem`), cartões (`SettingsCard`), interruptor (`ToggleSwitch`), prévia (`WidgetPreview`, valores de exemplo) e as seções Início, Métricas (ligar/desligar e ordenar, unidade da RAM), Aparência (layout, tema, cor de destaque, opacidade, tamanho do texto, compacto), Comportamento (sempre visível, travar, iniciar com o Windows via chave Run, intervalo, °C/°F, alerta de temperatura) e Sobre (estado do PawnIO, pasta das configurações). Gravação automática com atraso de 250 ms (`SettingsSession`), preservando a posição do widget. `--settings <secao>` abre direto numa seção; segunda abertura traz a janela existente para frente. Widget: desenho movido para `Rendering/WidgetRenderer` (compartilhado com a prévia), layout vertical, tema claro, alerta em vermelho, recarga em tempo real via `Settings/SettingsWatcher` (testado: tema, layout e unidade mudaram em ~1 s), opacidade. Build Release: 0 avisos, 0 erros — Falta: temperatura da CPU (precisa do PawnIO, que o app não instala), testar "sempre visível" manualmente, nenhum commit feito.

- 28/11/2026 — Claude — Fases 2 e 3 na branch `claude/fase-2-3`. Novos: `Sensors/GpuUsageReader` (PDH, buffer nativo reaproveitado, sem strings por leitura; exigiu `AllowUnsafeBlocks`), `Sensors/ITemperatureSource` e `Sensors/LhmTemperatureSource` (único arquivo que usa a LHM; habilita só CPU/GPU; prefere a GPU dedicada), `MetricSource`. `SensorService` cria/descarta leitores na thread de fundo conforme `Configure(...)` e isola a criação da LHM num método sem inline. `SensorSnapshot` ganhou GPU % e temperaturas. `OverlayForm` agora monta os grupos pela ordem de `settings.Metrics` (`CPU 34% —  GPU 24% 67°  RAM 83%`), respeita `compact`, `temperatureUnit` (°C/°F), RAM em % ou GB e `accentColor`; posição salva agora é aceita sobre a barra de tarefas. Bandeja: "Reiniciar como administrador" (UAC; a nova instância espera a antiga liberar o mutex). Build Release: 0 avisos, 0 erros — Falta: testar elevação e temperatura da CPU (precisa do usuário aceitar o UAC), conferir efeito na bateria da GPU dedicada, nenhum commit feito.

- 26/11/2026 — Claude — .NET 10 SDK (10.0.404) instalado via winget. `dotnet build -c Release`: 0 avisos, 0 erros (corrigido o WFO1000 em `OverlayForm.Locked`). Widget abriu no canto superior direito mostrando CPU e RAM, com cantos arredondados; `--settings` abriu e encerrou o processo ao fechar; WM_CLOSE fecha o widget sem erro e grava a posição no `settings.json`. Memória medida (tabela acima) — Falta: conferir valores contra o Gerenciador de Tarefas, teste .NET Framework 4.8 (D-09), primeiro commit.
- 26/11/2026 — Claude — Fase 0 e esqueleto da Fase 1: `git init`, `docs/` (PROJETO e PROGRESSO movidos para cá), `CLAUDE.md` (importa o `AGENTS.md`), `.gitignore`, `.editorconfig`, `MonitorDesempenho.sln` e projeto `src/MonitorDesempenho` (`net10.0-windows`, WinForms, x64, ajustes da D-11). Código: `Program` (modos widget e `--settings`, instância única por mutex), `OverlayForm` (sem borda, sempre no topo, fora do Alt+Tab, arrastável, desenho GDI sem alocação no `OnPaint`, redesenha só quando o valor muda, escala por DPI, posição salva e validada, modo travado click-through), `TrayController` (mostrar/ocultar, travar, Configurar…, Sair), `Sensors/` (CPU por `GetSystemTimes`, RAM por `GlobalMemoryStatusEx`, `SensorService` com timer de 1 s fora da UI e pausa quando oculto), `Settings/` (esquema completo do JSON com serialização gerada em compilação e gravação segura), `SettingsWindow/SettingsForm` (esqueleto 960 × 610 com menu lateral) e `Native/NativeMethods` — **Falta:** o código **não foi compilado** porque não há .NET SDK instalado; nenhum commit feito; medir memória; teste .NET Framework 4.8 (D-09). Bandeja, mutex, posição salva e modo travado foram adiantados da Fase 4 de forma mínima (sem `FileSystemWatcher`, sem escolha de métricas). Opacidade não é aplicada ainda (Fase 5).

- 26/11/2026 — Claude — Documentação atualizada (v1.1): `AGENTS.md` e `docs/PROJETO.md` ganharam a arquitetura em dois processos, a janela de personalização, as decisões D-07 a D-12 e as fases ajustadas — Falta o usuário escolher o nome e criar o repositório e a solução .NET.
- 26/11/2026 — Claude — Criados `AGENTS.md`, `CLAUDE.md`, `docs/PROJETO.md` e `docs/PROGRESSO.md` — Falta criar o repositório e a solução .NET.

## Problemas conhecidos

- O `settings.json` só é criado quando há algo a gravar (ex.: posição ao fechar ou arrastar).
- Ícone da bandeja provisório (`SystemIcons.Application`).
