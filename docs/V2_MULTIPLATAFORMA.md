# InfoTech v2.0 — Arquitetura multiplataforma e matriz de decisões

> Documento da Fase A. Ele define a direção da refatoração antes que projetos, dependências ou comportamento de produção sejam alterados. A versão Windows existente continua sendo a referência funcional até cada etapa receber validação.

## 1. Objetivo da v2.0

Levar o InfoTech para Windows, Linux e macOS preservando os princípios que tornaram a versão Windows viável: widget leve, leituras no máximo a cada segundo, nenhum serviço residente extra, nenhuma telemetria e Configurações em processo separado.

A v2.0 não é uma troca de interface em massa. Ela separa progressivamente as regras portáveis das integrações de cada sistema operacional. O Windows permanece em Windows Forms durante toda a primeira versão multiplataforma; Linux e macOS recebem uma interface compartilhada própria, sem carregar suas dependências no binário Windows.

## 2. Princípios inegociáveis

1. **Windows não regride.** O projeto atual, a UI WinForms, o instalador e os sensores Windows continuam funcionando enquanto o núcleo é extraído.
2. **Capacidade explícita.** A interface só habilita um recurso quando a plataforma e o ambiente atual o suportam; caso contrário, explica a limitação com texto e ação possível.
3. **Nenhuma leitura extra.** Alertas, histórico e interface reutilizam o mesmo `SensorSnapshot`; não criam polling, timer ou processo adicional.
4. **Leitura opcional sob demanda.** Temperaturas e GPU só inicializam os provedores que realmente forem necessários pela configuração ativa.
5. **Portabilidade não apaga particularidades.** Posição, inicialização automática, permissões e integração de desktop pertencem à plataforma; perfis e aparência pertencem ao usuário.
6. **Sem WebView, Electron ou daemon.** A nova UI não pode introduzir motor web, serviço persistente ou telemetria.
7. **Migração reversível e segura.** Toda gravação usa arquivo temporário + substituição; um backup incompatível nunca substitui a configuração atual.

### 2.1 Regra obrigatória para mudanças futuras

Uma entrega implementada no Windows não passa a existir automaticamente no Linux ou no macOS. Toda mudança nova deve declarar sua camada: regra portável no `Core`/`Runtime`, adaptador de sistema, ou interface de cada host. Somente a regra portátil pode ser reutilizada diretamente; sensores, janelas, bandeja, atalhos, permissões, notificações, inicialização e posicionamento exigem implementação e validação próprias por plataforma.

O host não deve exibir um recurso como ativo sem aplicá-lo de verdade. Enquanto um adaptador não existir ou o ambiente não o permitir, a interface deve indicar indisponibilidade e seu motivo, sem dados simulados ou promessas implícitas de paridade. Cada alteração deve registrar os alvos validados em `docs/PROGRESSO.md` e manter a matriz de capacidades atualizada.

## 3. Arquitetura alvo

```text
                         ┌────────────────────────────────────┐
                         │           InfoTech.Core             │
                         │ modelos · perfis · histórico        │
                         │ alertas · backup · migrações        │
                         └───────────────▲────────────────────┘
                                         │
                         ┌───────────────┴────────────────────┐
                         │         InfoTech.Runtime            │
                         │ ciclo de snapshots · contratos      │
                         │ capacidades · visibilidade          │
                         └───────▲─────────────────▲──────────┘
                                 │                 │
                 ┌───────────────┘                 └───────────────┐
                 │                                                   │
┌────────────────▼───────────────┐                 ┌───────────────▼────────────────┐
│ InfoTech (Windows existente)   │                 │ InfoTech.Desktop (Avalonia)     │
│ WinForms · Win32 · LHM · PDH   │                 │ widget/configurações Linux/macOS │
│ Inno Setup · bandeja Windows   │                 │ adaptadores Linux e macOS        │
└────────────────────────────────┘                 └────────────────────────────────┘
```

### 3.1 Projetos previstos

| Projeto | Target | Responsabilidade | Não pode conter |
|---|---|---|---|
| `InfoTech.Core` | `net10.0` | modelos, perfis, métricas, histórico, alertas, esquema de backup e migração | UI, P/Invoke, arquivos de plataforma, sensores |
| `InfoTech.Runtime` | `net10.0` | contratos, ciclo de snapshot, política de economia e capacidades | WinForms, Avalonia, caminhos fixos ou chamada nativa direta |
| `InfoTech` | `net10.0-windows` | host Windows existente e adaptadores Windows | referência a Avalonia |
| `InfoTech.Desktop` | `net10.0` | host Avalonia para Linux/macOS e adaptadores selecionados em runtime | código exclusivo Windows fora de adaptadores |
| projetos de teste | `net10.0` ou conforme host | testes unitários e de integração isolada | acesso a hardware real por padrão |

`net10.0-linux` e `net10.0-macos` não serão usados como TFMs: a seleção de Linux/macOS ocorrerá por runtime identifier no publish (`linux-x64`, `linux-arm64`, `osx-arm64`, `osx-x64`) e por adaptadores de plataforma.

### 3.2 Processos em todas as plataformas

Cada host mantém dois modos de execução:

```text
processo widget (residente)              processo --settings (temporário)
├─ ciclo de sensores                     ├─ interface de personalização
├─ widget e menu nativo                  ├─ prévia local
├─ histórico em memória                  └─ encerra integralmente ao fechar
└─ observa a configuração no disco
```

O canal continua sendo um arquivo de configuração gravado atomicamente e observado pelo `FileSystemWatcher`. Nenhum socket, pipe, serviço local ou memória compartilhada será introduzido para sincronizar widget e Configurações.

## 4. Domínios compartilhados e adaptadores

### 4.1 Núcleo portável

- `MetricDefinition`, `MetricSetting`, ordem e unidade;
- perfis Padrão, Completo, Compacto e Personalizado;
- `SensorSnapshot` com valores opcionais;
- histórico circular fixo e suas estatísticas;
- regra de alerta e histerese;
- versão, validação e serialização de backup manual;
- normalização e migração de configurações;
- diagnóstico baseado em capacidades declaradas, sem iniciar sensores.

### 4.2 Contratos de plataforma

```text
ISensorProvider          leitura e disponibilidade de métricas
IConfigurationLocation   caminho XDG/App Support/%APPDATA%
IWidgetPlacement         posição, monitor e limites visíveis
ITrayIntegration         menu e visibilidade quando disponíveis
INotificationService     alerta nativo quando disponível
IGlobalShortcutService   atalho global condicionado a permissões
IAutostartService        inicialização explícita por plataforma
IFullscreenObserver      modo foco condicionado a eventos suportados
IPlatformCapabilities    estado explicável de cada recurso
```

Nenhuma dessas interfaces permitirá uma plataforma fingir suporte: ausência, permissão negada ou limitação do compositor retornam capacidade indisponível e uma explicação para a tela **Sobre**.

## 5. Configuração portátil e estado local

| Camada | Conteúdo | Pode cruzar sistemas? |
|---|---|---|
| Preferências portáveis | métricas, perfis, layout, tema, opacidade, cor, escala, alertas, histórico, intervalo | Sim |
| Estado de janela | posição, monitor, proporção, âncora, visibilidade | Somente se a plataforma reconhecer o contexto; caso contrário usa posição segura |
| Integração do sistema | bandeja, atalho global, iniciar com o sistema, elevação, foco | Não; é mantida ou solicitada explicitamente no destino |

Os diretórios previstos são:

| Sistema | Diretório de configuração |
|---|---|
| Windows | `%APPDATA%\InfoTech` |
| Linux | `$XDG_CONFIG_HOME/InfoTech`, com fallback para `~/.config/InfoTech` |
| macOS | `~/Library/Application Support/InfoTech` |

O backup manual continuará sendo um envelope JSON versionado. Importar um arquivo Windows em Linux/macOS aplica apenas preferências portáveis; campos de integração local são ignorados e informados ao usuário, nunca convertidos em permissões ou inicialização automática.

## 6. Fontes de sensores planejadas

| Sistema | CPU/RAM | Temperaturas | GPU | Regra inicial |
|---|---|---|---|---|
| Windows | APIs atuais | LHM/PawnIO sob demanda | PDH; LHM somente se necessário | comportamento existente preservado |
| Linux | `/proc/stat` e `/proc/meminfo` | `/sys/class/thermal` e `/sys/class/hwmon` sob demanda | `/sys/class/drm` se houver fonte confiável | nunca chamar `nvidia-smi` em loop |
| macOS | APIs nativas de host/memória | indisponível inicialmente | indisponível inicialmente | mostrar `—` e diagnóstico, sem comandos privilegiados |

Para macOS, comandos como `powermetrics` não entram na base inicial por exigirem privilégios e não atenderem à meta de execução leve. Temperatura e GPU passam a uma fase posterior somente após uma fonte nativa confiável ser validada.

## 7. Suporte por ambiente desktop

| Capacidade | Windows | Linux X11 | Linux Wayland | macOS |
|---|---:|---:|---:|---:|
| Widget sem borda | completo | completo | condicionado ao compositor | completo |
| Sempre no topo | completo | melhor esforço | condicionado ao compositor | melhor esforço |
| Click-through | completo | melhor esforço | pode não ser permitido | avaliação nativa |
| Bandeja/menu | completo | depende do desktop | depende do desktop | menu bar |
| Atalho global | completo | depende do desktop | frequentemente bloqueado | exige permissão |
| Modo foco | completo | melhor esforço | condicionado ao compositor | integração nativa posterior |
| Posição por monitor | completo | completo | parcial | completo |

O alvo inicial de validação Linux será Ubuntu LTS x64 em sessão X11. Wayland é suportado como compatibilidade por capacidade, não como promessa de paridade. macOS começa por Apple Silicon (`osx-arm64`); Intel entra após validação.

## 8. Matriz de pendências e recomendações

Status: **aprovado** = decisão confirmada pelo usuário em 08/12/2026; **adotado nesta Fase A** = documentação/planejamento, sem mudança funcional.

| ID | Decisão pendente | Recomendação | Impacto em responsividade, portabilidade e arquitetura | Status |
|---|---|---|---|---|
| P-01 | UI Linux/macOS | Adotar Avalonia apenas em `InfoTech.Desktop` | Alta portabilidade sem alterar a memória/binário Windows; exige medir o host Unix separadamente | Aprovado |
| P-02 | UI Windows | Manter WinForms na v2.0 | Menor risco e melhor responsividade no Windows já validado; evita reescrita visual simultânea | Aprovado |
| P-03 | Núcleo extraído | Criar `InfoTech.Core` e `InfoTech.Runtime` antes de hosts novos | Reduz duplicação e torna testes rápidos; exige extração incremental com gates de regressão | Adotado nesta Fase A |
| P-04 | Linux de referência | Ubuntu 26.04 LTS x64 em GNOME/Wayland como referência; X11 apenas como fallback | Reflete a remoção da sessão GNOME/Xorg; limitações do compositor continuam declaradas por capacidade | Atualizado em 08/12/2026 |
| P-05 | Wayland | Priorizar XWayland dentro da sessão Wayland quando disponível e usar Wayland nativo só como fallback | Mantém a sessão GNOME/Wayland, mas usa o backend Avalonia mais maduro para menu, arraste e pedido de janela acima das demais; sem burlar permissões do compositor | Atualizado em 08/12/2026 |
| P-06 | Base macOS | Entregar CPU/RAM + UI completa; temperatura/GPU como indisponíveis inicialmente | Entrega valor sem comandos privilegiados nem sensores frágeis; reduz risco de suporte | Aprovado |
| P-07 | Configuração | Separar preferências portáveis de integração local | Importação Windows/Linux/macOS segura; impede restaurar permissões ou autostart indevidamente | Adotado nesta Fase A |
| P-08 | Processo de Configurações | Preservar `--settings` separado em todos os hosts | Mantém o widget residente pequeno e elimina memória da UI ao fechar | Adotado nesta Fase A |
| P-09 | Sensores Linux | Usar `/proc` e `sysfs`; não usar comandos recorrentes | Baixo custo e sem dependência externa; GPU pode ficar indisponível de forma honesta | Aprovado |
| P-10 | Sensores macOS | APIs nativas apenas; sem `powermetrics`/root | Menos cobertura inicial, mas boa responsividade e segurança | Aprovado |
| P-11 | Empacotamento Linux | Começar com `.tar.gz` autocontido + `.desktop` | Menor superfície de distribuição; `.deb`, AppImage e Flatpak só após validação | Aprovado |
| P-12 | Empacotamento macOS | `.app`/`.dmg` de teste para `osx-arm64` | Distribuição clara; assinatura/notarização depende de Mac e Apple Developer ID | Aprovado |
| P-13 | Atualizações Unix | Consulta manual abre a Release, sem download/instalação guiada inicial | Evita fluxos inseguros e diferenças de pacote; mantém a regra sem rede automática | Aprovado |
| P-14 | CI | Builds por SO depois que cada host existir; não bloquear a extração inicial por infraestrutura | Feedback cedo sem atrasar o núcleo; macOS CI pode ter custo | Aprovado |

## 9. Fases posteriores e gates de aceite

| Fase | Entrega | Gate obrigatório antes de avançar |
|---|---|---|
| B | Extrair `Core` sem host novo | build/testes Windows; medição de memória sem regressão material |
| C | Extrair `Runtime` e adaptadores Windows | widget Windows, Configurações separadas, sensores sob demanda e perfis validados |
| D | Shell Avalonia Linux/macOS sem sensores | widget, `--settings`, persistência e importação portável funcionam sem processo extra |
| E | Linux CPU/RAM/temperaturas e integração por capacidade | validação em Ubuntu 26.04 Wayland; indisponibilidades explicadas; medição de CPU/RAM |
| F | Base macOS CPU/RAM | validação em Apple Silicon; `.app` abre e fecha sem processos órfãos |
| G | Recursos condicionais | cada capacidade limitada é explicada; nenhuma tentativa de burlar Wayland/permissões |
| H | Pacotes, CI e Release v2.0 | artefatos por SO, matriz de testes e medições documentadas |

Nenhuma fase posterior começa se a anterior quebrar o build Windows, aumentar materialmente a memória residente sem justificativa medida ou misturar código específico de plataforma no núcleo.

## 10. Critérios de aceite da Fase A

- [x] Arquitetura-alvo separa núcleo, runtime e hosts.
- [x] Regras de desempenho e privacidade são explicitamente preservadas.
- [x] Windows, Linux e macOS possuem escopo inicial e limitações documentadas.
- [x] Configurações portáveis são separadas de integrações locais.
- [x] Existe matriz de pendências com recomendação, impacto e estado.
- [x] Usuário aprovou os itens P-01, P-02, P-04 a P-06 e P-09 a P-14 em 08/12/2026.

## 11. Critérios de aceite da Fase B

- [x] `InfoTech.Core` usa somente `net10.0`, sem UI, P/Invoke, arquivos de plataforma ou dependências NuGet.
- [x] Modelos de configuração, perfis, posição, política de economia, snapshot, histórico circular, alertas e backup estão no núcleo.
- [x] O atalho global foi reduzido a uma combinação de teclas virtual portável; o registro por `RegisterHotKey` continua no host Windows.
- [x] O host Windows referencia o núcleo sem mudança no ciclo de sensores, na UI ou nos processos.
- [x] Compilação Release da solução e suíte xUnit concluídas sem avisos (40 testes).
- [ ] Medição manual da memória privada do widget no Windows para confirmar ausência de regressão material antes da Fase C.

## 12. Critérios de aceite da Fase C

- [x] `InfoTech.Runtime` usa somente `net10.0`, referencia apenas o núcleo e não possui dependências NuGet.
- [x] O ciclo de snapshots usa um único timer de disparo único, intervalo mínimo de um segundo e uma leitura por vez.
- [x] O contrato `ISensorProvider` isola a plataforma; `WindowsSensorProvider` conserva CPU/RAM nativos, PDH e LHM sob demanda.
- [x] Opções de leitura, capacidades declaradas e motivos automáticos de visibilidade possuem contratos neutros no runtime.
- [x] O host WinForms continua a executar widget e Configurações em processos separados, usando o adaptador Windows.
- [x] Compilação Release e suíte xUnit passam sem avisos (45 testes).
- [ ] Validação manual no Windows: perfis, abertura de Configurações, ocultação, leitura sob demanda e memória privada do widget.

## 13. Critérios de aceite da Fase D

- [x] `InfoTech.Desktop` usa Avalonia isoladamente, sem referência a WinForms ou ao host Windows.
- [x] Os modos widget e `--settings` são processos distintos e usam o mesmo JSON de preferências.
- [x] Linux usa XDG com fallback para `~/.config`; macOS usa `~/Library/Application Support/InfoTech`.
- [x] O shell sem sensores comunica valores indisponíveis por `—`, sem inventar leituras nem iniciar polling.
- [x] A configuração salva perfis e aparência atomicamente; o widget observa alterações do arquivo.
- [x] O painel Linux/macOS tem navegação lateral, cartões responsivos e controles de perfis, métricas, aparência e backup; o widget oferece arraste e menu de contexto quando o compositor permitir.
- [x] Exportação/importação manual de JSON filtra explicitamente posição, atalho global, inicialização e permissões locais.
- [x] Publicação compilada para `linux-x64` e `osx-arm64` no ambiente de desenvolvimento.
- [ ] Validar o shell em Ubuntu 26.04 GNOME/Wayland e macOS Apple Silicon, incluindo encerramento sem processos órfãos.

## 14. Critérios de aceite da Fase E

- [x] CPU é calculada a partir de duas amostras de `/proc/stat`, no máximo uma vez por segundo, sem comandos externos.
- [x] RAM é calculada por `MemTotal` e `MemAvailable` de `/proc/meminfo`, sem processo ou dependência adicional.
- [x] GPU e temperaturas são descobertas somente quando a métrica está ligada, por arquivos `sysfs` expostos pelo driver; ausência continua como `—`.
- [x] O widget reutiliza o único `SensorSnapshot` para exibição, alerta visual e histórico circular; não há timer, polling ou processo adicional.
- [x] Sobre descreve pontualmente a disponibilidade de CPU/RAM/GPU/temperaturas no Linux, sem abrir leitores persistentes.
- [x] Parsers de `/proc` possuem cobertura automatizada e build/testes passam sem avisos.
- [ ] Validar no Ubuntu 26.04 GNOME/Wayland CPU/RAM reais, as indisponibilidades de GPU/temperatura e a pausa de leitura ao ocultar o widget; registrar memória privada e CPU em repouso.

## 15. Critérios de aceite da Fase F

- [x] macOS seleciona um provedor próprio no host Avalonia, sem carregar código Linux no ciclo de leituras.
- [x] CPU é calculada com duas amostras de `host_processor_info` (Mach), no mesmo timer único do runtime e no máximo uma vez por segundo.
- [x] RAM usa `host_statistics64`, `host_page_size` e `sysctlbyname("hw.memsize")`, sem comandos externos, root ou dependências adicionais.
- [x] GPU e temperaturas permanecem explicitamente indisponíveis; a tela Sobre explica que `powermetrics` e privilégios não são usados.
- [x] Os cálculos portáveis de CPU/RAM macOS possuem cobertura automatizada; publicação autocontida `osx-arm64` compila e o script `tools/publicar-macos.ps1` cria a estrutura `.app`.
- [ ] Validar em Apple Silicon: abrir/fechar `InfoTech.app`, confirmar CPU/RAM reais, confirmar ausência honesta de GPU/temperaturas, ausência de processos órfãos e registrar CPU/memória em repouso.

## 16. Critérios de aceite da Fase G

- [x] `IPlatformCapabilities` recebe uma matriz concreta no host Avalonia, avaliada uma única vez na abertura do processo, sem polling de compositor ou janelas.
- [x] O painel desabilita controles de integração sem adaptador real e informa o motivo junto ao próprio controle; preferências importadas não passam a ser aplicadas silenciosamente.
- [x] O menu do widget marca ações indisponíveis e apresenta a explicação ao acioná-las; não tenta aplicar click-through, atalho, foco ou permissões inexistentes.
- [x] Sobre lista as capacidades de bandeja, topo, arraste, atalho, click-through, foco, posição, inicialização e notificações para o ambiente atual.
- [x] XWayland e macOS expõem somente os recursos de janela entregues pelo host como melhor esforço; Wayland nativo não promete topo ou arraste quando o compositor não pode garanti-los.
- [x] A matriz de capacidades possui testes automatizados para XWayland, Wayland nativo e macOS; build/testes passam sem avisos.
- [ ] Validar manualmente no Ubuntu 26.04 Wayland/XWayland e no macOS Apple Silicon as mensagens e estados desabilitados, sem processos extras nem tentativas de burlar permissões.

## 17. Critérios de aceite da Fase H

- [x] Existe uma suíte `InfoTech.Portable.Tests` em `net10.0`, executável em Windows, Linux e macOS, que cobre núcleo, runtime, provedores Linux/macOS e matriz de capacidades sem depender do host WinForms.
- [x] O workflow de CI restaura, compila e executa os testes portáveis em Windows, Ubuntu e macOS; os testes exclusivos do host Windows continuam executados apenas em Windows.
- [x] O workflow de Release cria artefatos autocontidos para Windows x64, Linux x64 e macOS Apple Silicon, com checksum SHA-256 de cada pacote.
- [x] A publicação Linux produz `tar.gz` com executável autocontido e lançador `.desktop`; a macOS produz `InfoTech.app` compactado; Windows preserva Setup, ZIP e checksum já existentes.
- [x] A Release é criada/atualizada por tag `v*` e anexa somente os arquivos distribuíveis, sem inserir certificados, tokens ou segredos no repositório.
- [x] O procedimento de validação, publicação manual, tag e ressalvas de assinatura/notarização está documentado em `docs/RELEASE_V2.md`.
- [ ] Executar a matriz de CI no GitHub e conferir os três artefatos gerados na primeira tag de teste.
- [ ] Registrar medições reais de CPU/memória e validações manuais em Windows, Ubuntu 26.04 Wayland/XWayland e macOS Apple Silicon.
- [ ] Assinar/notarizar a distribuição macOS com credenciais Apple Developer antes de uma distribuição pública; assinar o instalador Windows se houver certificado disponível.
