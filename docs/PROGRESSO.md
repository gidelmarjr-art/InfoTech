# PROGRESSO — Monitor de Desempenho

Memória compartilhada entre Claude, Codex e o usuário. **Todo agente deve ler este arquivo antes de começar e atualizá-lo ao terminar.**

## Estado atual

- Fase atual: **Fase 1 — Esqueleto da janela e teste de runtime** (widget .NET 10 compilado e testado; falta o teste com .NET Framework 4.8)
- Última fase concluída: nenhuma
- Branch principal: `main`

## Em andamento

Liste aqui o que cada agente está fazendo agora, para evitar que dois mexam nos mesmos arquivos.

| Agente | Branch | Tarefa | Arquivos que está editando |
|---|---|---|---|
| — | — | — | — |

## Próximos passos

1. Conferir CPU % e RAM % contra o Gerenciador de Tarefas (validação (a) da seção 5 do PROJETO).
2. Teste de runtime da D-09: esqueleto em .NET Framework 4.8 e comparação de memória.
3. Primeiro commit (Fase 0) e branch `claude/fase-1`.
4. **O usuário escolhe o nome definitivo do projeto** (candidatos em `docs/PROJETO.md`, seção 15).
5. Adicionar GPU (Fase 2), testando primeiro os contadores do Windows.

## Medições de memória

Preencher a partir da Fase 1. Use a coluna "Memória (conjunto de trabalho privado)" do Gerenciador de Tarefas → Detalhes.

| Data | Agente | Versão/branch | Situação | Memória privada | Observação |
|---|---|---|---|---|---|
| 26/11/2026 | Claude | .NET 10 (build Release, sem single-file) | (1) widget só com CPU e RAM, ~8 s após abrir | 10,6 MB | Working set total 50 MB; 17 threads; CPU média do app 0,08% em 10 s |
| 26/11/2026 | Claude | .NET 10 (build Release, sem single-file) | (1) widget só com CPU e RAM, ~40 s após abrir | 7,1 MB | Medido pelo contador WorkingSetPrivate (WMI), equivalente à coluna do Gerenciador |
| 26/11/2026 | Claude | .NET 10 (build Release, sem single-file) | `--settings` aberto (esqueleto) | 8,0 MB | Processo separado; ao fechar a janela, encerrou por completo |

Situações a medir: (1) widget só com CPU e RAM; (2) widget com temperaturas ligadas; (3) janela de personalização aberta e depois fechada. No teste da D-09, medir o esqueleto em .NET moderno e em .NET Framework 4.8.

## Decisões tomadas

Decisões técnicas fixas estão em `docs/PROJETO.md`, seção 5. Registre aqui decisões novas, com data.

- 26/11/2026 — Stack definida: C# com .NET, Windows Forms, LibreHardwareMonitorLib.
- 26/11/2026 — Escopo ampliado: além do widget, haverá uma janela de personalização (≈ 960 × 610 px, tamanho do Explorador de Arquivos) com seções Início, Métricas, Aparência, Comportamento e Sobre (RF-11 a RF-17).
- 26/11/2026 — Estratégia de leveza adotada (D-07 a D-12): janela de personalização em processo separado (`--settings`); LHM carregada só sob demanda; widget desenhado direto no formulário; GC não concorrente e `InvariantGlobalization`; comparação .NET moderno x .NET Framework 4.8 por medição na Fase 1; `EmptyWorkingSet` só como último recurso.
- 26/11/2026 — Projeto é de uso pessoal e de portfólio do autor. Nome definitivo ainda em aberto; "Monitor de Desempenho" é provisório.

## Registro de trabalho

Formato: `data — agente — o que mudou — o que falta`. Entradas mais recentes no topo.

- 26/11/2026 — Claude — .NET 10 SDK (10.0.404) instalado via winget. `dotnet build -c Release`: 0 avisos, 0 erros (corrigido o WFO1000 em `OverlayForm.Locked`). Widget abriu no canto superior direito mostrando CPU e RAM, com cantos arredondados; `--settings` abriu e encerrou o processo ao fechar; WM_CLOSE fecha o widget sem erro e grava a posição no `settings.json`. Memória medida (tabela acima) — Falta: conferir valores contra o Gerenciador de Tarefas, teste .NET Framework 4.8 (D-09), primeiro commit.
- 26/11/2026 — Claude — Fase 0 e esqueleto da Fase 1: `git init`, `docs/` (PROJETO e PROGRESSO movidos para cá), `CLAUDE.md` (importa o `AGENTS.md`), `.gitignore`, `.editorconfig`, `MonitorDesempenho.sln` e projeto `src/MonitorDesempenho` (`net10.0-windows`, WinForms, x64, ajustes da D-11). Código: `Program` (modos widget e `--settings`, instância única por mutex), `OverlayForm` (sem borda, sempre no topo, fora do Alt+Tab, arrastável, desenho GDI sem alocação no `OnPaint`, redesenha só quando o valor muda, escala por DPI, posição salva e validada, modo travado click-through), `TrayController` (mostrar/ocultar, travar, Configurar…, Sair), `Sensors/` (CPU por `GetSystemTimes`, RAM por `GlobalMemoryStatusEx`, `SensorService` com timer de 1 s fora da UI e pausa quando oculto), `Settings/` (esquema completo do JSON com serialização gerada em compilação e gravação segura), `SettingsWindow/SettingsForm` (esqueleto 960 × 610 com menu lateral) e `Native/NativeMethods` — **Falta:** o código **não foi compilado** porque não há .NET SDK instalado; nenhum commit feito; medir memória; teste .NET Framework 4.8 (D-09). Bandeja, mutex, posição salva e modo travado foram adiantados da Fase 4 de forma mínima (sem `FileSystemWatcher`, sem escolha de métricas). Opacidade não é aplicada ainda (Fase 5).

- 26/11/2026 — Claude — Documentação atualizada (v1.1): `AGENTS.md` e `docs/PROJETO.md` ganharam a arquitetura em dois processos, a janela de personalização, as decisões D-07 a D-12 e as fases ajustadas — Falta o usuário escolher o nome e criar o repositório e a solução .NET.
- 26/11/2026 — Claude — Criados `AGENTS.md`, `CLAUDE.md`, `docs/PROJETO.md` e `docs/PROGRESSO.md` — Falta criar o repositório e a solução .NET.

## Problemas conhecidos

- O `settings.json` só é criado quando há algo a gravar (ex.: posição ao fechar ou arrastar).
- Ícone da bandeja provisório (`SystemIcons.Application`).
