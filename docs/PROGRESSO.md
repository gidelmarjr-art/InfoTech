# PROGRESSO — Monitor de Desempenho

Memória compartilhada entre Claude, Codex e o usuário. **Todo agente deve ler este arquivo antes de começar e atualizá-lo ao terminar.**

## Estado atual

- Fase atual: **Fases 2 e 3 — GPU e temperaturas** (implementadas na branch `claude/fase-2-3`; falta testar a temperatura da CPU como administrador). Pendente da Fase 1: teste com .NET Framework 4.8 (D-09).
- Última fase concluída: nenhuma
- Branch principal: `main`

## Em andamento

Liste aqui o que cada agente está fazendo agora, para evitar que dois mexam nos mesmos arquivos.

| Agente | Branch | Tarefa | Arquivos que está editando |
|---|---|---|---|
| Claude | `claude/fase-2-3` | GPU % e temperaturas (Fases 2 e 3) | `Sensors/*`, `OverlayForm.cs`, `TrayController.cs`, `Program.cs`, `Native/NativeMethods.cs`, `.csproj` |

## Próximos passos

1. Testar "Reiniciar como administrador" e ver se a temperatura da CPU aparece (depende do driver PawnIO estar instalado; o app não instala drivers).
2. Conferir se a leitura de temperatura da NVIDIA MX570 impede a GPU dedicada de dormir (consumo de bateria). Se impedir, avaliar ler só quando ela já estiver ativa.
3. Conferir CPU %, GPU % e RAM % contra o Gerenciador de Tarefas.
4. Teste de runtime da D-09 (.NET Framework 4.8). A LHM 0.9.6 tem versão net472, então o teste é viável.
5. Fase 4: janela de configurações e `FileSystemWatcher` (o `SensorService.Configure` já aceita ligar/desligar em tempo real).
6. **O usuário escolhe o nome definitivo do projeto** (candidatos em `docs/PROJETO.md`, seção 15).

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

Situações a medir: (1) widget só com CPU e RAM; (2) widget com temperaturas ligadas; (3) janela de personalização aberta e depois fechada. No teste da D-09, medir o esqueleto em .NET moderno e em .NET Framework 4.8.

## Decisões tomadas

Decisões técnicas fixas estão em `docs/PROJETO.md`, seção 5. Registre aqui decisões novas, com data.

- 26/11/2026 — Stack definida: C# com .NET, Windows Forms, LibreHardwareMonitorLib.
- 26/11/2026 — Escopo ampliado: além do widget, haverá uma janela de personalização (≈ 960 × 610 px, tamanho do Explorador de Arquivos) com seções Início, Métricas, Aparência, Comportamento e Sobre (RF-11 a RF-17).
- 26/11/2026 — Estratégia de leveza adotada (D-07 a D-12): janela de personalização em processo separado (`--settings`); LHM carregada só sob demanda; widget desenhado direto no formulário; GC não concorrente e `InvariantGlobalization`; comparação .NET moderno x .NET Framework 4.8 por medição na Fase 1; `EmptyWorkingSet` só como último recurso.
- 26/11/2026 — Projeto é de uso pessoal e de portfólio do autor. Nome definitivo ainda em aberto; "Monitor de Desempenho" é provisório.

- 28/11/2026 — GPU % pelos contadores "GPU Engine" do Windows (PDH, sem dependência nova). Validação (c) da seção 5 do PROJETO: os contadores bastam, a LHM não é necessária para o GPU %; custo medido em ~8 MB e CPU desprezível.
- 28/11/2026 — Temperatura da CPU só é pedida à LibreHardwareMonitor quando o app está como administrador (sem admin a leitura é impossível e a parte de CPU da LHM custava ~20 MB à toa). Sem admin o widget mostra "—".
- 28/11/2026 — Dependência adicionada com aprovação do usuário: `LibreHardwareMonitorLib` 0.9.6 (traz HidSharp, System.Management, System.IO.Ports e outras como transitivas; só carregadas sob demanda).

## Registro de trabalho

Formato: `data — agente — o que mudou — o que falta`. Entradas mais recentes no topo.

- 28/11/2026 — Claude — Fases 2 e 3 na branch `claude/fase-2-3`. Novos: `Sensors/GpuUsageReader` (PDH, buffer nativo reaproveitado, sem strings por leitura; exigiu `AllowUnsafeBlocks`), `Sensors/ITemperatureSource` e `Sensors/LhmTemperatureSource` (único arquivo que usa a LHM; habilita só CPU/GPU; prefere a GPU dedicada), `MetricSource`. `SensorService` cria/descarta leitores na thread de fundo conforme `Configure(...)` e isola a criação da LHM num método sem inline. `SensorSnapshot` ganhou GPU % e temperaturas. `OverlayForm` agora monta os grupos pela ordem de `settings.Metrics` (`CPU 34% —  GPU 24% 67°  RAM 83%`), respeita `compact`, `temperatureUnit` (°C/°F), RAM em % ou GB e `accentColor`; posição salva agora é aceita sobre a barra de tarefas. Bandeja: "Reiniciar como administrador" (UAC; a nova instância espera a antiga liberar o mutex). Build Release: 0 avisos, 0 erros — Falta: testar elevação e temperatura da CPU (precisa do usuário aceitar o UAC), conferir efeito na bateria da GPU dedicada, nenhum commit feito.

- 26/11/2026 — Claude — .NET 10 SDK (10.0.404) instalado via winget. `dotnet build -c Release`: 0 avisos, 0 erros (corrigido o WFO1000 em `OverlayForm.Locked`). Widget abriu no canto superior direito mostrando CPU e RAM, com cantos arredondados; `--settings` abriu e encerrou o processo ao fechar; WM_CLOSE fecha o widget sem erro e grava a posição no `settings.json`. Memória medida (tabela acima) — Falta: conferir valores contra o Gerenciador de Tarefas, teste .NET Framework 4.8 (D-09), primeiro commit.
- 26/11/2026 — Claude — Fase 0 e esqueleto da Fase 1: `git init`, `docs/` (PROJETO e PROGRESSO movidos para cá), `CLAUDE.md` (importa o `AGENTS.md`), `.gitignore`, `.editorconfig`, `MonitorDesempenho.sln` e projeto `src/MonitorDesempenho` (`net10.0-windows`, WinForms, x64, ajustes da D-11). Código: `Program` (modos widget e `--settings`, instância única por mutex), `OverlayForm` (sem borda, sempre no topo, fora do Alt+Tab, arrastável, desenho GDI sem alocação no `OnPaint`, redesenha só quando o valor muda, escala por DPI, posição salva e validada, modo travado click-through), `TrayController` (mostrar/ocultar, travar, Configurar…, Sair), `Sensors/` (CPU por `GetSystemTimes`, RAM por `GlobalMemoryStatusEx`, `SensorService` com timer de 1 s fora da UI e pausa quando oculto), `Settings/` (esquema completo do JSON com serialização gerada em compilação e gravação segura), `SettingsWindow/SettingsForm` (esqueleto 960 × 610 com menu lateral) e `Native/NativeMethods` — **Falta:** o código **não foi compilado** porque não há .NET SDK instalado; nenhum commit feito; medir memória; teste .NET Framework 4.8 (D-09). Bandeja, mutex, posição salva e modo travado foram adiantados da Fase 4 de forma mínima (sem `FileSystemWatcher`, sem escolha de métricas). Opacidade não é aplicada ainda (Fase 5).

- 26/11/2026 — Claude — Documentação atualizada (v1.1): `AGENTS.md` e `docs/PROJETO.md` ganharam a arquitetura em dois processos, a janela de personalização, as decisões D-07 a D-12 e as fases ajustadas — Falta o usuário escolher o nome e criar o repositório e a solução .NET.
- 26/11/2026 — Claude — Criados `AGENTS.md`, `CLAUDE.md`, `docs/PROJETO.md` e `docs/PROGRESSO.md` — Falta criar o repositório e a solução .NET.

## Problemas conhecidos

- O `settings.json` só é criado quando há algo a gravar (ex.: posição ao fechar ou arrastar).
- Ícone da bandeja provisório (`SystemIcons.Application`).
