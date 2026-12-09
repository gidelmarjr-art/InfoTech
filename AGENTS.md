# AGENTS.md — InfoTech

Instruções para agentes de IA (Codex, Claude Code e outros). Este arquivo é a **fonte única de verdade** das regras do projeto. O `CLAUDE.md` apenas importa este arquivo, então **edite aqui**, nunca duplique regras no `CLAUDE.md`.

## Leia antes de qualquer tarefa

1. `docs/PROJETO.md` — especificação completa (requisitos, arquitetura, decisões, fases).
2. `docs/PROGRESSO.md` — estado atual, o que já foi feito e o que está em andamento.

Se algo aqui contradiz `docs/PROJETO.md`, vale o `docs/PROJETO.md`. Avise o usuário sobre a contradição.

## O que é o projeto

Widget flutuante e **muito leve** para Windows 11 que mostra, em tempo real, uso e temperatura de CPU, RAM e GPU. Inspirado no widget "Desempenho" do Xbox Game Bar. A janela fica sempre no topo, pode ser arrastada para qualquer lugar da tela e não atrapalha o uso do computador.

Além do widget, o app tem uma **janela de personalização** (960 × 735 px por padrão, tamanho escolhido pelo usuário) com menu lateral e cartões estilo Configurações do Windows 11, onde o usuário escolhe o que o widget exibe e como.

O projeto é de uso pessoal e também peça de portfólio do usuário. O nome definitivo é **InfoTech** (decidido em 28/11/2026; antes era "Monitor de Desempenho", nome provisório que ainda aparece no histórico do `PROGRESSO.md`).

Prioridade número 1: **consumir o mínimo possível de RAM e CPU**.

## Arquitetura em dois modos (decisão D-07)

O mesmo `.exe` roda em dois modos:

- **Modo widget** (padrão): fica residente com o widget e o ícone da bandeja. É a única coisa que roda o tempo todo.
- **Modo `--settings`**: abre a janela de personalização em um **processo separado**, iniciado pelo menu da bandeja (`Process.Start(Environment.ProcessPath, "--settings")`). Ao fechar a janela, o processo **encerra por completo**, devolvendo toda a memória ao Windows.

A comunicação é só pelo `settings.json`: o painel grava, o widget percebe a mudança com `FileSystemWatcher` e recarrega. Não crie a janela de configuração dentro do processo do widget.

## Regra de evolução multiplataforma (v2.0+)

Uma alteração feita no Windows **não é automaticamente entregue** ao Linux ou ao macOS. Antes de implementar um recurso, classifique-o e valide o alvo correspondente:

- regra, modelo, perfil, histórico ou política sem API de sistema deve ficar em `InfoTech.Core`/`InfoTech.Runtime` e receber testes portáveis;
- sensor, janela, bandeja, atalho, inicialização, posição, notificação e permissão dependem de adaptador e validação próprios em cada sistema;
- interface compartilhada só pode expor uma preferência como ativa depois que o adaptador daquela plataforma realmente a aplicar;
- se ainda não houver implementação ou permissão, mostre a indisponibilidade e o motivo. Nunca simule suporte nem replique uma integração do Windows por suposição.

Assim, uma funcionalidade só é considerada multiplataforma quando o núcleo compartilhado e cada adaptador/UI prometido foram implementados e validados. Registre no `docs/PROGRESSO.md` quais plataformas foram verificadas e quais ficaram pendentes.

## Stack

- Linguagem: C#
- Runtime: **.NET 10** (`net10.0-windows`, LTS). Decidido pelo usuário em 28/11/2026 após a medição da D-09: o .NET Framework 4.8 foi comparado e descartado (veja `docs/PROJETO.md`, seção 5)
- Interface: Windows Forms (escolhido por ser mais leve que WPF); o widget desenha direto no formulário (GDI+), sem pilha de controles
- Sensores: APIs nativas do Windows (P/Invoke) para CPU % e RAM %; `LibreHardwareMonitorLib` (NuGet) **somente sob demanda**, para temperaturas e, se necessário, GPU
- Configuração: JSON em `%APPDATA%\InfoTech\settings.json`
- Plataforma: Windows 11, x64

## Estrutura de pastas

```
InfoTech/
├─ AGENTS.md
├─ CLAUDE.md
├─ docs/
│  ├─ PROJETO.md
│  └─ PROGRESSO.md
├─ src/InfoTech/
│  ├─ Program.cs      (escolhe o modo: widget ou --settings)
│  ├─ OverlayForm.cs  (widget flutuante)
│  ├─ TrayController.cs
│  ├─ SettingsWindow/ (janela de personalização; só usada no modo --settings)
│  ├─ Sensors/        (CPU/RAM nativos; GPU por PDH; temperaturas via LHM sob demanda)
│  ├─ Settings/       (AppSettings, leitura/gravação do JSON, FileSystemWatcher)
│  ├─ Rendering/      (WidgetRenderer: desenho do widget, usado também pela prévia)
│  ├─ Ui/             (ícones Segoe Fluent, menu da bandeja, logo do app)
│  ├─ Native/         (P/Invoke: NativeMethods.cs)
│  ├─ Assets/         (app.ico, gerado por tools/gerar-icone.ps1)
│  └─ app.manifest
├─ installer/         (InfoTech.iss: instalador Inno Setup)
├─ tools/             (scripts auxiliares: gerar-icone.ps1, publicar.ps1, RuntimeTest)
└─ InfoTech.sln
```

## Comandos (PowerShell)

```powershell
dotnet restore
dotnet build -c Release
dotnet run --project src/InfoTech                 # modo widget
dotnet run --project src/InfoTech -- --settings   # modo janela de personalização
powershell -ExecutionPolicy Bypass -File tools/publicar.ps1   # .exe único + zip + Setup.exe em publish/ (sem compressão do .exe: ela dobra a memória)
```

Sempre rode `dotnet build -c Release` antes de dizer que uma tarefa está pronta. O build deve passar **sem warnings novos**.

## Convenções de código

- Identificadores (classes, métodos, variáveis) em **inglês**.
- Comentários, textos da interface e documentação em **português do Brasil**.
- Um arquivo por classe pública. Nomes em `PascalCase` (tipos, métodos) e `camelCase` (variáveis locais); campos privados com `_prefixo`.
- Nullable habilitado (`<Nullable>enable</Nullable>`). Não suprima warnings sem justificar em comentário.
- Sem dependências NuGet novas sem avisar o usuário (cada dependência custa tamanho e memória).
- Commits no padrão Conventional Commits, em português: `feat: adiciona leitura de GPU`, `fix: corrige posição ao trocar de monitor`.

## Regras de desempenho (inegociáveis)

Estas regras existem porque o objetivo do app é ser leve. Não as quebre para "facilitar" o código.

1. Atualizar os sensores no **máximo a cada 1 segundo**. Nunca mais rápido por padrão.
2. Ler sensores **fora da thread da interface** e só atualizar os controles na thread da UI.
3. **A LibreHardwareMonitor só é carregada e iniciada se o usuário ligar temperatura (ou GPU, se ela for necessária para o sensor).** Com essas opções desligadas, a biblioteca não entra na memória. Quando o usuário desligar, faça `Dispose` do `Computer`.
4. Dentro da LHM, habilitar no `Computer` **somente** o que é usado (CPU, GPU, memória). Nada de disco, rede, placa-mãe, controlador etc.
5. **Não alocar objetos no laço de atualização**: reutilize `StringBuilder`, fontes, pincéis e canetas. Nunca crie `Font` ou `Brush` dentro de `OnPaint`.
6. **Só redesenhar o widget quando algum valor exibido mudou.**
7. Sem animações, sem gráficos pesados, sem imagens grandes, sem bibliotecas de UI de terceiros. **Proibido WebView2, Electron ou qualquer engine web.**
8. Pausar a leitura quando a janela estiver oculta.
9. Sem rede, sem telemetria, sem logs em disco por padrão.
10. **A janela de personalização nunca roda no processo do widget** (decisão D-07).
11. Liberar tudo no encerramento (`Dispose` do `Computer`, timers, `FileSystemWatcher` e ícone da bandeja).

### Configurações do runtime (no `.csproj`)

Estas propriedades fazem parte da meta de leveza. Não remova sem medir e avisar o usuário:

```xml
<ServerGarbageCollector>false</ServerGarbageCollector>
<ConcurrentGarbageCollection>false</ConcurrentGarbageCollection>   <!-- evita thread extra de coleta -->
<InvariantGlobalization>true</InvariantGlobalization>               <!-- não carrega dados de cultura -->
```

Com `InvariantGlobalization`, formate números manualmente (por exemplo `value.ToString("0")` com `CultureInfo.InvariantCulture`) e não dependa de formatos regionais.

Não use `EmptyWorkingSet` nem truques parecidos para "baixar" o número do Gerenciador de Tarefas: o efeito é em parte cosmético (o Windows move páginas para o disco e elas voltam sob demanda). Só como último recurso, depois de medir sem ele e com aprovação do usuário.

Metas medidas em `docs/PROJETO.md` (RNF-01 a RNF-04). Se uma mudança piorar essas metas, avise antes de seguir.

## Trabalhando com mais de um agente ao mesmo tempo

O usuário usa **Claude e Codex em paralelo** neste repositório. Para não haver conflito:

- Antes de começar, rode `git status` e `git pull`. Leia `docs/PROGRESSO.md`.
- **Cada agente trabalha na sua própria branch**: `claude/<tarefa>` ou `codex/<tarefa>`. Nunca commite direto na `main`.
- Para rodar dois agentes ao mesmo tempo sem pisar um no outro, use **git worktree**: uma pasta separada por agente (veja `docs/PROJETO.md`, seção 14).
- **Não edite o mesmo arquivo que outro agente está editando.** Se `docs/PROGRESSO.md` indicar que um arquivo está "em andamento" por outro agente, escolha outra tarefa ou pergunte ao usuário.
- Faça commits pequenos e frequentes, uma ideia por commit.
- Ao terminar uma tarefa, **adicione uma entrada em `docs/PROGRESSO.md`** (data, agente, o que mudou, o que falta). Esse arquivo é a memória compartilhada entre os agentes.
- Não reformate arquivos inteiros nem renomeie coisas sem necessidade: isso gera conflitos de merge para o outro agente.

## O que NÃO fazer

- Não migrar para Electron, Tauri, WPF ou outra stack sem o usuário pedir. A escolha de stack é uma decisão registrada. A comparação .NET moderno x .NET Framework 4.8 já foi feita e decidida (D-09: .NET 10); não reabra sem o usuário pedir.
- Não embutir a janela de personalização no processo do widget.
- Não iniciar a LibreHardwareMonitor se nenhuma métrica que dependa dela estiver ligada.
- Não adicionar gráficos, histórico em disco, conta de usuário, sincronização ou qualquer recurso fora do escopo de `docs/PROJETO.md`.
- Não pedir permissão de administrador por padrão no manifest (veja decisão D-05 em `docs/PROJETO.md`).
- Não inventar valores de sensor: se uma leitura não estiver disponível, mostre `—`.
- Não instalar drivers nem alterar configurações do sistema do usuário por conta própria. Exceção registrada (D-13): o **instalador do app** oferece instalar o PawnIO, com caixinha visível e consentimento de quem instala, baixando o instalador oficial (nunca embutido nem silencioso sem o usuário saber).

## Definição de pronto

Uma tarefa só está pronta quando:

- [ ] `dotnet build -c Release` passa sem warnings novos.
- [ ] O app abre, mostra os valores e fecha sem erro.
- [ ] As regras de desempenho acima continuam respeitadas.
- [ ] A memória do widget foi medida (Gerenciador de Tarefas → Detalhes → memória privada) e o número foi registrado em `docs/PROGRESSO.md` se a tarefa mexeu em sensores, interface ou runtime.
- [ ] `docs/PROGRESSO.md` foi atualizado.
- [ ] Os critérios de aceite da fase em `docs/PROJETO.md` foram atendidos.
