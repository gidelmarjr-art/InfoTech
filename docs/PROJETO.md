# InfoTech — Especificação do Projeto

> Nome definitivo: **InfoTech** (decidido em 28/11/2026; antes, "Monitor de Desempenho", provisório). A base Windows permanece na linha 1.x; a arquitetura proposta para a linha 2.0 está em [V2_MULTIPLATAFORMA.md](V2_MULTIPLATAFORMA.md).
> Este documento é lido por humanos e por agentes de IA (Claude, Codex). Mudanças de escopo ou de decisão devem ser registradas aqui.

## 1. Visão

Um widget flutuante para Windows 11, parecido com o widget "Desempenho" do Xbox Game Bar, que mostra uso e temperatura de **CPU**, **RAM** e **GPU** em tempo real. Deve ficar na tela onde a pessoa quiser, por cima de outros apps (inclusive sobre a barra de favoritos de um navegador), e consumir o mínimo possível de memória e processador. A v2.0 planeja hosts próprios para Linux e macOS, sem reescrever de imediato o host Windows já validado.

O app tem duas partes: o **widget** (sempre residente, minúsculo) e a **janela de personalização**, do tamanho de uma janela do Explorador de Arquivos do Windows (960 × 735 px por padrão, tamanho escolhido pelo usuário em 28/11/2026), onde o usuário escolhe o que é exibido e como. A janela de personalização roda em processo separado e só existe enquanto está aberta (decisão D-07).

O projeto é de **uso pessoal e de portfólio** do autor.

## 2. Objetivos e não-objetivos

**Objetivos**
- Mostrar CPU %, RAM %, GPU % e temperaturas de CPU e GPU.
- Ser leve a ponto de ser esquecido: o monitor não pode ser o motivo de o computador ficar lento.
- Ser instalável ou executável com um clique, sem exigir que o usuário instale nada além do próprio app.
- Servir como projeto de portfólio e de aprendizado.

**Não-objetivos (por enquanto)**
- Histórico em disco, gráficos longos, relatórios.
- Monitoramento remoto, rede, conta de usuário, sincronização.
- Suporte a Windows 10.
- Paridade irrestrita entre Windows, Linux e macOS: recursos dependentes de permissões ou compositor são condicionais e documentados na v2.0.
- Overlay dentro de jogos em tela cheia exclusiva (limitação do sistema; em tela cheia sem borda funciona).

## 3. Requisitos funcionais

| ID | Requisito |
|---|---|
| RF-01 | Exibir uso de CPU, RAM e GPU em porcentagem. |
| RF-02 | Exibir temperatura de CPU e GPU em °C quando disponível; mostrar `—` quando não houver leitura. |
| RF-03 | Janela sem borda, sempre no topo, arrastável com o mouse. |
| RF-04 | Salvar e restaurar a posição da janela. Se o monitor salvo não existir mais, abrir no canto do monitor principal. |
| RF-05 | "Travar posição" (impede arrastar) e, separado, "Ignorar o mouse" (click-through: o widget fica visível e o clique atravessa). Separados a pedido do usuário em 30/11/2026. |
| RF-06 | Ícone na bandeja do sistema com menu: mostrar/ocultar, travar posição, escolher métricas, iniciar com o Windows, reiniciar como administrador, sair. |
| RF-07 | Escolher quais métricas aparecem (por exemplo, só CPU e RAM). |
| RF-08 | Opção de iniciar com o Windows. |
| RF-09 | Permitir uma única instância do app aberta ao mesmo tempo. |
| RF-10 | Mudar de cor por limiar (por exemplo, valor alto em destaque). Fase de polimento. |
| RF-11 | Janela de personalização (960 × 735 px) aberta pelo menu da bandeja, com menu lateral à esquerda e área de conteúdo com cartões e interruptores, no estilo das Configurações do Windows 11. |
| RF-12 | Seções da janela: **Início** (prévia ao vivo do widget e visão geral), **Métricas**, **Aparência**, **Comportamento** e **Sobre**. |
| RF-13 | Em **Métricas**: escolher quais métricas aparecem (CPU %, temperatura da CPU, RAM em % ou GB, GPU %, temperatura da GPU) e a ordem delas. |
| RF-14 | Em **Aparência**: layout horizontal ou vertical, tema, cor de destaque, opacidade e tamanho do texto. |
| RF-15 | Em **Comportamento**: travar posição, iniciar com o Windows, intervalo de atualização, unidade de temperatura (°C ou °F) e limites de alerta (por exemplo, mudar de cor acima de 80 °C). |
| RF-16 | As mudanças feitas na janela aparecem no widget em tempo real (o painel grava o `settings.json` e o widget recarrega). |
| RF-17 | O menu da bandeja tem o item "Configurar", que abre a janela de personalização em um processo separado. |
| RF-18 | A bandeja e a seção **Sobre** permitem verificar manualmente se existe uma nova Release do InfoTech. |
| RF-19 | Perfis de exibição **Padrão**, **Completo**, **Compacto** e um único **Personalizado** salvam métricas, layout, opacidade e posição; podem ser alternados em Início e pela bandeja. Alterar métricas ou aparência de um preset ativa Personalizado sem mudar o preset. |
| RF-20 | Ao desligar todas as métricas, o widget é ocultado automaticamente e os leitores opcionais são liberados. Ativar qualquer métrica o exibe novamente; “Mostrar widget” restaura o último perfil que continha métricas. |
| RF-21 | Com notificações de temperatura ativadas, o Windows avisa quando CPU ou GPU cruzar o limite configurado. O alerta usa a leitura existente, não cria polling adicional e só volta a disparar após a temperatura sair da faixa crítica. |
| RF-22 | A janela de Configurações permite navegação integral por teclado, expõe nomes e descrições aos leitores de tela, mostra foco visível e comunica seleção, alertas e estados também por texto ou ícone. |
| RF-23 | O widget mantém em memória um histórico circular de, no máximo, cinco minutos e mostra, pelo menu da bandeja ou pela aba **Histórico** de Configurações, mínimos, máximos e médias recentes de CPU, GPU, RAM e temperaturas disponíveis. O diálogo se atualiza somente quando a leitura existente chega. O histórico não gera gráficos, arquivos, polling ou canal residente entre processos e é limpo ao encerrar o widget. |
| RF-24 | Em **Sobre**, o diagnóstico de sensores explica os pré-requisitos das leituras de CPU, RAM, GPU e temperaturas conforme as métricas selecionadas, indicando ações como ativar a métrica, instalar o PawnIO, executar como administrador ou atualizar o driver. O diagnóstico não inicia sensores adicionais. |
| RF-25 | Em **Comportamento**, o usuário pode ativar e escolher um atalho global para mostrar ou ocultar o widget, inclusive com outro aplicativo em foco. |
| RF-26 | O menu de contexto do widget e da bandeja oferece atalhos rápidos de aparência para tema, opacidade e layout, aplicados imediatamente e persistidos no perfil Personalizado. |
| RF-27 | O modo foco oculta automaticamente o widget quando outro aplicativo ocupa toda a tela e o restaura ao sair; o modo economia reduz o intervalo na bateria e mantém as leituras pausadas quando oculto. |
| RF-28 | Em **Comportamento**, a fixação inteligente de posição pode encaixar o widget nos cantos e preservar sua posição relativa ao monitor quando a resolução ou os monitores mudam. |
| RF-29 | Em **Sobre**, o usuário pode exportar manualmente perfis e preferências para um JSON versionado e importar um backup validado. A restauração atualiza o widget pelo `settings.json`, sem sincronização automática, telemetria ou alteração silenciosa da inicialização do Windows. |
| RF-30 | A linha 2.0 separa regras portáveis de adaptadores de plataforma, preserva o host Windows e só habilita recursos Linux/macOS quando a capacidade e a permissão forem confirmadas. |

## 4. Requisitos não funcionais

Os valores abaixo são **metas de projeto**, a serem medidas (seção 14), não garantias.

| ID | Meta |
|---|---|
| RNF-01 | Memória (working set) em repouso: abaixo de 40 MB. |
| RNF-02 | Uso médio de CPU do próprio app: abaixo de 1%. |
| RNF-03 | Intervalo de atualização padrão: 1 segundo. |
| RNF-04 | Abrir em menos de 1 segundo. |
| RNF-05 | Estável por 24 horas sem aumento contínuo de memória. |
| RNF-06 | Sem telemetria e sem acesso automático à rede. Exceções: download opcional do PawnIO durante a instalação (D-13) e consulta manual de atualizações, iniciada exclusivamente pelo usuário (D-14). |
| RNF-07 | Nítido em qualquer escala de tela (DPI per-monitor). |
| RNF-08 | A janela de personalização não pode aumentar a memória do processo do widget: ela roda em outro processo, que encerra ao fechar a janela. |
| RNF-09 | Com temperatura e GPU desligadas nas configurações, a LibreHardwareMonitorLib não é carregada no processo do widget. |
| RNF-10 | Alvo de memória do widget **sem** a LHM carregada: 20 a 40 MB; com temperaturas ligadas, um pouco mais. São estimativas a validar na Fase 1, não medições. |

## 5. Decisões técnicas

| ID | Decisão | Motivo | Alternativas descartadas |
|---|---|---|---|
| D-01 | C# com .NET | Biblioteca de sensores nativa do ecossistema e app leve | Python (interpretador embutido), Electron (centenas de MB) |
| D-02 | Windows Forms | Mais leve que WPF; cantos arredondados no Win11 via DWM | WPF (mais RAM), Tauri (WebView2 pesa mais) |
| D-03 | `LibreHardwareMonitorLib` para temperaturas, **carregada só sob demanda** | Lê sensores de CPU e GPU sem depender de programa externo; é a parte mais pesada, então só entra na memória se o usuário ligar temperatura/GPU | Ler WMI (temperatura quase sempre indisponível); carregar sempre |
| D-04 | Uso de CPU e RAM por chamadas nativas (`GetSystemTimes`, `GlobalMemoryStatusEx`) | Custo mínimo e não exige administrador | Ler tudo pela LHM (mais pesado) |
| D-05 | App abre **sem** administrador; temperatura de CPU só com elevação opcional | Evita o aviso do Windows a cada abertura e permite iniciar com o Windows sem atrito | `requireAdministrator` no manifest |
| D-06 | Configuração em JSON em `%APPDATA%` | Simples, legível, sem dependências | Registro do Windows |
| D-07 | **Janela de personalização em processo separado**: o mesmo `.exe` abre com `--settings` e encerra ao fechar a janela | O .NET não devolve ao Windows toda a memória de uma janela fechada dentro do mesmo processo; encerrar o processo devolve tudo. O widget fica só com widget e bandeja | Criar/destruir a janela dentro do processo do widget |
| D-08 | Comunicação widget ↔ painel somente via `settings.json` + `FileSystemWatcher` | Custo quase nulo, sem IPC, sem servidor local | Pipes nomeados, sockets, memória compartilhada |
| D-09 | **Runtime: .NET 10** (decidido pelo usuário em 28/11/2026, após medir o mesmo esqueleto nos dois runtimes com `tools/RuntimeTest`) | O 4.8 gastou ~4 MB a menos no esqueleto (5,4 x 9,3 MB) e teria pacote bem menor, mas a diferença é ~10% do total do app (~38 MB) e migrar exigiria reescrever partes que usam APIs modernas e perderia o modo escuro dos controles nativos. Aceito: .exe autocontido de ~107 MB (zip de ~44 MB) | .NET Framework 4.8; decidir por palpite |
| D-10 | Widget desenhado direto no formulário (GDI+), redesenhando só quando um valor muda; um único timer de 1 s fora da thread da UI | Menos objetos e menos trabalho por segundo do que uma pilha de `Label` e painéis | Vários controles; animações |
| D-11 | Ajustes de runtime no `.csproj`: GC não concorrente e `InvariantGlobalization=true` | Evita uma thread extra de coleta e o carregamento de dados de cultura (números formatados manualmente) | Configurações padrão |
| D-12 | `EmptyWorkingSet` fica como **último recurso**, só depois de medir sem ele | O efeito é em parte cosmético: o Windows manda páginas ao disco e elas voltam sob demanda | Usar desde o início |
| D-13 | **Instalador (Inno Setup) oferece instalar o PawnIO**: caixinha marcada "Instalar o driver PawnIO"; se marcada, o instalador baixa o `PawnIO_setup.exe` do link oficial do autor e o executa (decidido pelo usuário em 29/11/2026) | O instalador assinado do PawnIO não tem licença de redistribuição ("All rights reserved"), então não é embutido; baixar na hora usa o arquivo oficial. A internet é usada só durante a instalação; o app continua sem rede (RNF-06) | Embutir o instalador do PawnIO; só abrir o site |
| D-14 | **Atualizações por consulta iniciada pelo usuário ao GitHub Releases**: a bandeja e a seção Sobre consultam a última Release após clique; a janela de Configurações faz uma única consulta ao ser aberta pelo usuário e sinaliza o resultado em Início. A API pública é a fonte principal; se o GitHub informar limite anônimo excedido, o feed público de Releases identifica a versão e abre sua página, sem credenciais. Quando a Release disponibiliza `Setup.exe` e seu SHA-256, o usuário pode confirmar o download, que é validado antes de abrir o instalador. As notas completas aparecem em área rolável com Markdown básico nativo | Mantém a atualização sob controle do usuário, sem polling, telemetria ou custo residente: o widget nunca consulta a rede e o processo temporário de Configurações encerra ao fechar; o fallback evita falsos erros em redes que compartilham a cota pública do GitHub, sem introduzir token ou dependência | Consultar periodicamente em segundo plano; instalar sem confirmação; autoatualizador residente; token embutido; HTML/WebView para notas |
| D-15 | **Perfis de exibição com Personalizado único**: Padrão, Completo e Compacto são presets imutáveis de apresentação (métricas, layout, opacidade e posição). Ao editar Métricas ou Aparência, o estado atual é salvo em Personalizado e esse passa a ser o perfil ativo. Padrão mostra consumos de CPU, GPU e RAM sem temperaturas; Completo inclui temperaturas; Compacto limita-se a CPU e RAM, sem sensores adicionais, com opacidade total. Sem métrica ativa, o widget se oculta e “Mostrar widget” restaura o último perfil visível | Troca rápida, mantém todos os controles disponíveis, evita estados ambíguos e não adiciona timers ou dependências; selecionar Completo é uma ação explícita e pode carregar a LHM sob demanda | Perfis livres com criação/exclusão nesta fase; incluir inicialização, alertas ou tema da janela no perfil |
| D-16 | **Notificações de temperatura opt-in pela bandeja do Windows**: o alerta é avaliado quando o `SensorSnapshot` existente chega à interface; o mesmo sensor só pode alertar de novo depois de esfriar 2 °C abaixo do limite | Não adiciona timer, thread, consulta ou dependência; evita spam quando a temperatura oscila no limite | Polling exclusivo para alertas; notificação a cada leitura; serviço residente separado |
| D-17 | **Acessibilidade com controles nativos e foco desenhado nos componentes próprios**: a ordem de Tab segue a navegação lateral e os controles da página; cartões acionáveis, paleta, interruptores e botões de ícone expõem semântica e foco pelo teclado | Mantém a interface leve, sem biblioteca externa, e beneficia teclado e leitores de tela sem alterar o processo residente do widget | Camada de UI de terceiros; atalhos exclusivos do mouse; comunicar estado apenas por cor |
| D-18 | **Histórico recente circular e efêmero no processo do widget**: cada `SensorSnapshot` já entregue à interface é copiado para um array fixo de structs, dimensionado para até cinco minutos no intervalo configurado. A bandeja abre um diálogo temporário com mínimo, máximo e média, atualizado pelo próprio snapshot; a aba **Histórico** de Configurações exibe a cobertura e envia uma mensagem pontual para abrir esse diálogo no widget. O buffer é limpo ao encerrar | Não cria leitura extra, timer, gráfico, arquivo nem canal residente entre os processos; o custo residente é fixo e pequeno | Histórico em disco; gráficos contínuos; processo ou canal de comunicação adicional para a janela de Configurações |
| D-19 | **Diagnóstico estático de sensores em Sobre**: a janela temporária de Configurações combina apenas a métrica salva com uma consulta pontual ao registro do PawnIO para explicar a disponibilidade e a ação necessária. Não tenta consultar o processo do widget nem iniciar CPU/GPU/LHM | Mantém a arquitetura de dois processos sem IPC residente e não aumenta memória ou trabalho do widget | Fazer leitura extra de hardware no painel; carregar LHM só para diagnóstico; comunicar snapshots entre processos |
| D-20 | **Atalho global por RegisterHotKey**: o widget registra a combinação escolhida no handle já existente e recebe `WM_HOTKEY`; a configuração fica desligada por padrão e é recarregada pelo settings.json | Não exige hook global, polling, thread nem dependência; `MOD_NOREPEAT` evita alternâncias repetidas ao segurar a tecla | Gancho de teclado de baixo nível; timer para consultar teclas |
| D-21 | **Aparência rápida no menu compartilhado**: tema, opacidade e layout são submenus do mesmo ContextMenuStrip usado pelo widget e pela bandeja; cada ação aplica o renderizador e grava o perfil Personalizado | Não cria janela nem processo; reaproveita menu e persistência existentes | Duplicar menus; alterar presets prontos diretamente |
| D-22 | **Foco e economia por eventos do Windows**: o modo foco usa `EVENT_SYSTEM_FOREGROUND` e `EVENT_OBJECT_LOCATIONCHANGE` para reconhecer, sem consulta periódica, a janela ativa ao trocar de aplicativo, maximizar ou entrar/sair de tela cheia; economia reage a `SystemEvents.PowerModeChanged` e à visibilidade | Mantém CPU baixa: oculto continua sem leituras e na bateria usa no mínimo 3 s | Polling de janelas, energia ou bateria; serviço separado |
| D-23 | **Fixação inteligente por contexto de monitor**: quando ativada, a posição ainda é gravada em pixels para compatibilidade, mas também guarda o monitor, coordenadas proporcionais e a âncora de canto. O widget usa `SystemEvents.DisplaySettingsChanged` para reposicionar-se diante de resolução ou monitor alterado | Preserva a intenção visual sem consulta periódica, sem processo nem dependência; arquivos antigos continuam usando a posição absoluta existente | Polling de monitores; alterar a posição enquanto o widget está oculto; depender de APIs de terceiros |
| D-24 | **Backup manual versionado**: exportar cria um envelope JSON com formato e versão; importar valida integralmente o arquivo antes de substituir as preferências e preserva as opções de inicialização do Windows | Permite portabilidade e recuperação sem serviço, sincronização, telemetria ou alteração implícita de uma configuração externa ao app | Importar JSON arbitrário sem validação; copiar automaticamente arquivos; restaurar tarefas agendadas ou chave Run sem consentimento explícito |

> Pontos que **precisam ser validados na prática** antes de dar como certos: (a) se `GetSystemTimes` fica próximo o suficiente do número do Gerenciador de Tarefas, que usa outro cálculo; (b) quais sensores de GPU a LHM entrega no notebook do usuário (principalmente GPU integrada); (c) se o uso de GPU pelos contadores "GPU Engine" do Windows é leve o bastante para dispensar a LHM quando só o GPU % estiver ligado (decisão D-03 depende disso); (d) ~~o resultado do teste de runtime da D-09~~ (feito em 28/11/2026: .NET 10).

## 6. Arquitetura

```
PROCESSO 1 — modo widget (sempre residente)
┌───────────────┐    snapshot     ┌──────────────┐
│ SensorService │ ──────────────► │ OverlayForm  │
│ (thread de    │   a cada 1 s    │ (UI, desenha │
│  fundo)       │                 │  os valores) │
└──────┬────────┘                 └──────▲───────┘
       │ usa                             │ controla
┌──────▼─────────────┐            ┌──────┴───────┐
│ CPU/RAM nativo     │            │TrayController│── "Configurar" ──┐
│ LHM (só sob        │            │ (menu, ações)│                  │
│  demanda: temp/GPU)│            └──────┬───────┘                  │
└────────────────────┘                   │ lê (FileSystemWatcher)   │
                                  ┌──────▼───────┐                  │
                                  │settings.json │◄───── grava ─────┤
                                  └──────────────┘                  │
                                                                    │
PROCESSO 2 — modo --settings (só existe enquanto está aberto)       │
                                  ┌──────────────────────────┐      │
                                  │ SettingsWindow (~960×735)│◄─────┘
                                  │ menu lateral + cartões   │  Process.Start(--settings)
                                  └──────────────────────────┘
```

**Componentes**
- `Program`: lê os argumentos. Sem argumentos, sobe o widget; com `--settings`, sobe só a janela de personalização.
- `SettingsWindow`: janela de personalização (RF-11 a RF-17). Contém a prévia ao vivo na seção Início, que desenha um widget de exemplo com os valores atuais. Grava o `settings.json` a cada mudança e nada mais. Garante instância única (se já estiver aberta, traz a janela para frente).
- `SensorService`: roda em thread de fundo com um timer de 1 s. Produz um `SensorSnapshot` imutável (CPU %, RAM %, RAM usada em GB, GPU %, temperaturas nulas quando indisponíveis) e dispara um evento. Pausa quando a janela está oculta. **Só cria o `Computer` da LHM quando uma métrica que dependa dela estiver ligada**, e o descarta (`Dispose`) quando for desligada.
- `OverlayForm`: recebe o snapshot, atualiza o texto e chama `Invalidate()`. Desenha com GDI+ usando fontes e pincéis criados uma única vez.
- `TrayController`: ícone da bandeja e menu de contexto.
- `AppSettings`: classe simples serializada com `System.Text.Json`. No modo widget, um `FileSystemWatcher` observa o arquivo (com pequeno atraso para juntar gravações seguidas) e recarrega as configurações.
- `NativeMethods`: declarações P/Invoke (`GetSystemTimes`, `GlobalMemoryStatusEx`, estilos de janela, DWM).

## 7. Fontes de dados por métrica

| Métrica | Fonte | Precisa de administrador? |
|---|---|---|
| CPU % | `GetSystemTimes` (diferença entre leituras) | Não |
| RAM % e GB usados | `GlobalMemoryStatusEx` | Não |
| GPU % | A definir na Fase 2: contadores "GPU Engine" do Windows (não carregam a LHM) ou sensor de carga da LHM como fallback | Não, em geral |
| Temperatura GPU | LHM (sob demanda) | Em geral não |
| Temperatura CPU | LHM (sob demanda; acesso ao hardware por driver) | **Sim** |

A LHM só é carregada se o usuário ligar temperatura (ou se o GPU % precisar dela). Veja RNF-09.

Regra: se uma leitura falhar ou não existir, o campo mostra `—`. Nunca exibir zero no lugar de "sem dado".

## 8. Interface

**Layout inicial (horizontal, como no Game Bar)**

```
┌──────────────────────────────────────────┐
│  CPU 23% 54°   GPU 14% 48°   RAM 57%     │
└──────────────────────────────────────────┘
```

- Fundo escuro semitransparente, cantos arredondados (Windows 11), fonte do sistema (Segoe UI), tamanho legível.
- O perfil selecionado determina o conteúdo: Padrão mostra consumos, Completo acrescenta temperaturas e Compacto mostra CPU e RAM. Qualquer ajuste em Métricas ou Aparência ativa o perfil Personalizado, sem alterar os três presets.
- Se nenhuma métrica estiver ativa, o widget se oculta e a página Métricas explica o estado, com a ação “Mostrar widget” para restaurar o último perfil visível.
- Tamanho ajustado ao conteúdo; sem barra de título.
- Layout horizontal ou vertical, escolhido na janela de personalização.

**Janela de personalização** (referência de tamanho: a janela do Explorador de Arquivos do Windows 11, 960 × 735 px por padrão)

```
┌───────────────────────────────────────────────────────────┐
│ Configurações                                      _  □  X │
├──────────────┬────────────────────────────────────────────┤
│ ▸ Início     │   Prévia ao vivo                            │
│   Métricas   │   ┌───────────────────────────────┐        │
│   Aparência  │   │ CPU 23%   GPU 14%   RAM 57%   │        │
│   Comporta-  │   └───────────────────────────────┘        │
│   mento      │                                             │
│   Sobre      │   Visão geral · cartões e interruptores     │
└──────────────┴────────────────────────────────────────────┘
```

- Menu lateral à esquerda (como o painel de navegação do Explorador) e conteúdo à direita em cartões, no estilo das Configurações do Windows 11.
- Mudanças são gravadas na hora e o widget as aplica em tempo real; não há botão "Salvar".
- Mesma regra de leveza do widget: controles nativos do Windows Forms, sem biblioteca visual de terceiros e sem WebView.

**Comportamento da janela**
- `TopMost = true`, `FormBorderStyle = None`, `ShowInTaskbar = false`.
- Estilo `WS_EX_TOOLWINDOW` para não aparecer no Alt+Tab.
- Arrastar clicando em qualquer ponto da janela (quando não travada).
- Modo travado: `WS_EX_TRANSPARENT | WS_EX_LAYERED`. A saída do modo é pelo menu da bandeja.
- Posição salva ao soltar o mouse e ao fechar.

## 9. Configurações (`settings.json`)

```json
{
  "windowX": 100,
  "windowY": 100,
  "locked": false,
  "opacity": 0.85,
  "layout": "horizontal",
  "theme": "dark",
  "accentColor": "#4CC2FF",
  "fontScale": 1.0,
  "metrics": [
    { "id": "cpuUsage", "enabled": true },
    { "id": "cpuTemp",  "enabled": true },
    { "id": "gpuUsage", "enabled": true },
    { "id": "gpuTemp",  "enabled": true },
    { "id": "ramUsage", "enabled": true, "unit": "percent" }
  ],
  "temperatureUnit": "C",
  "alerts": { "tempWarnC": 80, "temperatureNotificationsEnabled": false },
  "startWithWindows": false,
  "alwaysOnTop": true,
  "settingsWindowTheme": "system",
  "lastVisibleDisplayProfile": "Padrão",
  "updateIntervalMs": 1000
}
```

`alwaysOnTop` (adicionado em 28/11/2026): mantém o widget acima de outros apps, inclusive da barra de tarefas. `settingsWindowTheme` (adicionado em 28/11/2026): tema da janela de configurações, `system` (padrão, segue o Windows), `light` ou `dark`. A **ordem** do array `metrics` é a ordem exibida no widget. O widget só carrega a LHM se algum item de temperatura (ou, se for o caso, de GPU) estiver com `enabled: true`.

Os perfis usam `activeDisplayProfile` e `displayProfiles`: cada perfil guarda a sua própria lista de métricas, layout, opacidade e posição. `Padrão` mostra os consumos de CPU, GPU e RAM; `Completo` habilita a leitura completa, incluindo temperaturas; `Compacto` mantém apenas CPU e RAM para não iniciar sensores adicionais. Não há um interruptor de “modo compacto”. Ao mudar uma métrica, sua ordem, unidade da RAM ou qualquer opção de Aparência, o app cria/atualiza o único perfil `Personalizado`, sem modificar os presets.

Se o arquivo não existir ou estiver corrompido, usar os valores padrão sem travar o app. Gravar sempre de forma segura (escrever em arquivo temporário e substituir), porque o widget pode estar lendo ao mesmo tempo que o painel grava.

## 10. Permissões e administrador

- O app abre normalmente, **sem** elevação.
- Sem administrador: CPU %, RAM % e GPU % funcionam; temperatura de CPU mostra `—`.
- Item de menu "Reiniciar como administrador" relança o app com elevação (`runas`) para liberar a temperatura de CPU.
- **Iniciar com o Windows com administrador** não funciona pela chave `Run` do registro sem pedir confirmação a cada boot. Para isso, a opção correta é criar uma **tarefa agendada** com privilégio mais alto (`schtasks /RL HIGHEST`). Tratar na Fase 6.
- O driver de acesso ao hardware usado pela LHM pode ser sinalizado por antivírus. Documentar isso no README final.

## 11. Empacotamento e distribuição

- Publicar como arquivo único autocontido:
  `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true`
- Opções para reduzir tamanho: compressão do single-file (`-p:EnableCompressionInSingleFile=true`). **Medido em 28/11/2026 e descartado**: o .exe cai de ~107 para ~49 MB, mas a memória privada do widget dobra (39 → 81 MB). O zip de distribuição já fica com ~44 MB. O *trimming* não é suportado com Windows Forms. Script: `tools/publicar.ps1`.
- Ícone próprio (`.ico`) e metadados de versão.
- Instalador com Inno Setup (`installer/InfoTech.iss`, gerado por `tools/publicar.ps1`): Arquivos de Programas, atalhos no Menu Iniciar, "iniciar com o Windows" opcional, desinstalação (mantém as configurações) e opção de instalar o PawnIO (D-13).
- Sem assinatura de código no início; o SmartScreen pode alertar na primeira execução.

## 12. Roadmap por fases

Cada fase só termina quando todos os critérios de aceite forem atendidos.

**Fase 0 — Preparação**
- Criar repositório, solução, `.gitignore` do .NET, `AGENTS.md`, `CLAUDE.md`, `docs/`.
- Aceite: `dotnet build` passa em um projeto vazio.

**Fase 1 — Esqueleto da janela e teste de runtime**
- Janela sem borda, sempre no topo, arrastável, mostrando CPU % e RAM % por chamadas nativas, desenhada direto no formulário.
- Aplicar as configurações de runtime da D-11 no `.csproj`.
- Fazer o esqueleto em **.NET moderno (arquivo único)** e em **.NET Framework 4.8** e comparar a memória privada de cada um no Gerenciador de Tarefas (D-09). Registrar os números em `docs/PROGRESSO.md` e decidir.
- Aceite: valores atualizam a cada 1 s; a janela pode ser arrastada; fecha sem erro; números do teste de runtime registrados.

**Fase 2 — GPU**
- Adicionar uso de GPU, testando primeiro os contadores "GPU Engine" (sem LHM) e usando a LHM como fallback.
- Aceite: valor próximo ao do Gerenciador de Tarefas; se não houver GPU legível, mostra `—`; registrar se a LHM foi necessária.

**Fase 3 — Temperaturas**
- Integrar a LHM **sob demanda** para temperatura de CPU e GPU (só habilitando CPU, GPU e memória); item "Reiniciar como administrador".
- Aceite: com administrador, mostra temperaturas; sem administrador, mostra `—` sem erros; com temperatura desligada, a LHM não é carregada (conferir pela memória do processo).

**Fase 4 — Bandeja, configuração e janela de personalização**
- Ícone na bandeja, menu, modo travado, salvar posição, instância única, `settings.json` com `FileSystemWatcher`.
- Modo `--settings` com a janela de personalização (960 × 735 px): menu lateral, seções Início, Métricas, Aparência, Comportamento e Sobre, prévia ao vivo.
- Aceite: fechar e reabrir mantém posição e escolhas; modo travado deixa o mouse atravessar; mudar uma opção na janela atualiza o widget em tempo real; ao fechar a janela, o processo `--settings` desaparece do Gerenciador de Tarefas e a memória do widget não aumenta.

**Fase 5 — Polimento visual**
- Cantos arredondados do Windows 11, opacidade, DPI per-monitor, cores por limiar, layout vertical, tema, cor de destaque e perfis de exibição.
- Aceite: visual nítido em duas escalas de tela diferentes.

**Fase 6 — Empacotamento**
- Publish em arquivo único, ícone, iniciar com o Windows (inclusive com administrador via tarefa agendada), README.
- Aceite: `.exe` roda em um Windows 11 limpo, sem instalar .NET.

**Fase 7 — Atualização guiada**
- Consulta pela bandeja/Sobre e uma única consulta ao abrir Configurações, com indicador em Início; exibição das novidades e download opcional do instalador.
- Publicar o checksum SHA-256 do `Setup.exe`; validar o arquivo antes de o abrir.
- Aceite: nenhuma consulta ou download em repouso; usuário pode cancelar o download; instalador só abre após validação bem-sucedida.

**Fase 8 — Perfis de exibição**
- Perfis Padrão, Completo e Compacto, com troca pela Início e pela bandeja; Padrão exibe apenas consumos, Completo dá leitura com temperaturas, e Compacto mostra só CPU e RAM. Alterações em Métricas ou Aparência ativam o único perfil Personalizado; cada perfil preserva métricas, layout, opacidade e posição.
- Aceite: trocar de perfil aplica o visual e a posição imediatamente; uma edição visual é mantida no perfil ativo; configurações globais e carregamento sob demanda da LHM permanecem inalterados.

**Fase 9 — Notificações de temperatura**
- Toggle em Comportamento para avisos nativos do Windows quando CPU ou GPU cruzar o limite já configurado.
- Reaproveitar o snapshot de sensores, agrupar CPU/GPU em um único aviso quando necessário e aplicar histerese de 2 °C antes de um novo alerta.
- Aceite: sem timer, thread, polling ou dependência adicional; desativado por padrão em instalações atualizadas; cada sensor alerta uma vez por entrada na faixa crítica.

**Fase 10 — Acessibilidade da janela de Configurações**
- Ordem de tabulação lógica entre a navegação lateral e os controles de cada página; setas alternam a seção quando o foco está no menu lateral.
- Foco visível em cartões acionáveis, botões de ícone, interruptores, paleta e navegação; Enter/Espaço ativam os controles próprios.
- `AccessibleName`, `AccessibleDescription` e papéis adequados para os controles próprios e suas ações; Esc cancela/fecha os diálogos de atualização.
- Aceite: estados ativos, seleção de cor e avisos são compreensíveis sem depender apenas de cor; sem dependência adicional ou alteração no processo do widget.

**Fase 11 — Histórico leve em memória**
- Buffer circular de structs para, no máximo, cinco minutos de amostras já lidas, sem arquivo, rede, timer ou polling novo.
- Item “Histórico recente” no menu do widget e da bandeja, e uma aba **Histórico** em Configurações, abrindo um diálogo temporário com mínimo, máximo e média de CPU, GPU, RAM e temperaturas quando disponíveis. O diálogo atualiza quando chega uma nova amostra, sem timer próprio.
- Aceite: não há gráfico contínuo no widget, não há persistência nem comunicação extra com Configurações, o resumo respeita leituras indisponíveis e o buffer é descartado ao encerrar o widget.

**Fase 12 — Diagnóstico de sensores**
- Em **Sobre**, listar CPU, RAM, GPU e temperaturas com pré-requisitos e ação objetiva para cada indisponibilidade conhecida.
- Reaproveitar a configuração atual e consultar apenas a instalação do PawnIO; o painel não cria leituras, timers, IPC residente nem carrega a LibreHardwareMonitor.
- Aceite: a mudança de métricas atualiza os textos do diagnóstico enquanto a janela está aberta; ausência do PawnIO, necessidade de administrador e limites de driver/hardware da GPU são compreensíveis sem depender apenas de cor.

**Fase 13 — Atalho global configurável**
- Ativação e seleção de combinação em Comportamento; mostra/oculta o widget pelo Windows mesmo com outro app em foco.
- Aceite: sem hook, polling ou thread adicional; o registro é liberado ao fechar e acompanha alterações no settings.json.

**Fase 14 — Atalhos rápidos de aparência**
- Submenu compartilhado entre widget e bandeja para alternar tema, opacidade e layout sem abrir Configurações.
- Aceite: a alteração é imediata, persistida no perfil Personalizado e não cria processo, timer ou dependência.

**Fase 15 — Modo foco e economia**
- Opções opt-in em Comportamento: ocultar o widget quando a janela ativa estiver maximizada/em tela cheia e reduzir o intervalo na bateria.
- Aceite: F11, maximização e saída desses estados atualizam o foco por eventos nativos; oculto continua sem leituras e não há polling novo.

**Fase 16 — Fixação inteligente de posição**
- Opção em Comportamento para encaixar ao soltar perto dos quatro cantos da tela.
- Salvar a posição em pixels, mas também como monitor, coordenadas proporcionais e âncora de canto; reagir à mudança de tela/resolução pelo evento do Windows.
- Aceite: ao mudar resolução, retirar um monitor ou trocar a área de trabalho, o widget permanece no mesmo canto ou posição relativa visível, sem polling.

**Fase 17 — Exportar e importar configurações**
- Ações manuais em Sobre para salvar ou restaurar perfis, métricas, aparência e posição em JSON versionado.
- Validar o backup integralmente antes de substituir a configuração e manter a inicialização do Windows como está.
- Aceite: o widget se atualiza pelo `settings.json` já observado, sem sincronização automática, telemetria, timer ou processo novo.

**Fase A (v2.0) — Arquitetura multiplataforma**
- Documentar a separação entre núcleo, runtime e hosts, a configuração portátil e as capacidades por plataforma.
- Registrar matriz de pendências e recomendações antes de adicionar Avalonia, projetos ou código de sensores Linux/macOS.
- Aceite: [V2_MULTIPLATAFORMA.md](V2_MULTIPLATAFORMA.md) aprovado pelo usuário para iniciar a extração incremental do núcleo.

**Fase H (v2.0) — Pacotes, CI e Release**
- Criar pacotes autocontidos para Windows x64, Linux x64 e macOS Apple Silicon, sempre com checksum SHA-256.
- Validar núcleo/runtime em CI nos três sistemas; manter os testes do host Windows somente no Windows.
- Acionar a Release por tag, sem armazenar certificados ou segredos de assinatura no repositório.
- Aceite: workflows e publicação documentados em [RELEASE_V2.md](RELEASE_V2.md), com validação manual e medições reais pendentes antes da distribuição pública.

**Ideias futuras (fora do escopo atual)**
- Mini gráfico (sparkline), disco e rede, perfis por monitor.

## 13. Riscos e mitigação

| Risco | Mitigação |
|---|---|
| Temperatura de CPU indisponível em alguns notebooks | Mostrar `—` e documentar a limitação |
| Antivírus sinalizar o driver de hardware | Avisar no README; código aberto |
| GPU integrada sem sensor de carga na LHM | Fallback pelos contadores "GPU Engine" |
| Consumo de memória crescer com o tempo | Teste de 24 h (RNF-05); revisar alocações no laço de atualização |
| LibreHardwareMonitorLib não ter versão compatível com .NET Framework 4.8 | O teste da D-09 decide; se não houver, ficar no .NET moderno |
| Painel gravar o `settings.json` enquanto o widget lê | Gravação segura (arquivo temporário + substituição) e pequeno atraso antes de recarregar |
| Abrir a janela de personalização duas vezes | Instância única do modo `--settings` |
| Estimativas de memória (20 a 40 MB) não se confirmarem | Medir na Fase 1 e ajustar as metas com base no número real |
| Dois agentes editarem o mesmo arquivo | Branches e worktrees separados (seção 14) |
| Janela em monitor desconectado | Validar posição salva ao abrir |

## 14. Testes, medição e trabalho com dois agentes

**Como medir memória e CPU**
- Gerenciador de Tarefas → aba Detalhes → colunas "Conjunto de trabalho (memória)" e **"Memória (conjunto de trabalho privado)"** do processo. Use a segunda como referência principal de comparação.
- Medir em três situações e anotar em `docs/PROGRESSO.md`: (1) widget só com CPU e RAM; (2) widget com temperaturas ligadas (LHM carregada); (3) janela de personalização aberta e depois fechada.
- Deixar aberto por 24 h e comparar o valor inicial com o final.
- Comparar o uso de CPU do app com o monitor ligado e desligado.

**Como usar Claude e Codex ao mesmo tempo com segurança**

```powershell
# dentro da pasta do repositório (main limpa)
git worktree add ../InfoTech-claude -b claude/fase-1
git worktree add ../InfoTech-codex  -b codex/fase-1-testes
```

- Abra o Claude Code na pasta `InfoTech-claude` e o Codex na `InfoTech-codex`. Cada um enxerga a sua própria cópia dos arquivos, então não sobrescrevem um ao outro.
- Dê a cada agente uma tarefa **diferente** e de arquivos diferentes (por exemplo: um faz `Sensors/`, outro faz `OverlayForm.cs`).
- Ao terminar, faça merge de cada branch na `main`, uma por vez, e rode o build.
- Para remover depois: `git worktree remove ../InfoTech-claude`.

## 15. Pontos em aberto

- Qual é a GPU do notebook (NVIDIA, AMD, Intel integrada ou duas)? Define o fallback de GPU.
- Layout padrão: horizontal (como o Game Bar) ou vertical? (A janela de personalização permitirá os dois.)
- ~~Nome definitivo do projeto~~ — decidido em 28/11/2026: **InfoTech**. Namespace, executável (`InfoTech.exe`), pasta `%APPDATA%\InfoTech` e documentos atualizados; configurações e "iniciar com o Windows" do nome antigo são migrados automaticamente.
- Distribuir só o `.exe` ou também um instalador?
- ~~Resultado do teste de runtime da Fase 1~~ — decidido em 28/11/2026: .NET 10 (D-09).
