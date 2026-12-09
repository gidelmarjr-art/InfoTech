<div align="center">

<img src="src/InfoTech/Assets/app.ico" width="72" alt="Logo do InfoTech" />

# InfoTech

**Os sinais vitais do seu PC, sempre à vista e quase sem pesar.**

Widget flutuante que mostra uso e temperatura de **CPU**, **GPU** e **RAM** em tempo real,
inspirado no widget "Desempenho" do Xbox Game Bar. O Windows 11 é a base estável; a v2.0 adiciona
Linux e macOS com capacidades explícitas por ambiente.

![Widget do InfoTech](docs/img/widget.png)

</div>

---

## Destaques

- **Leve de verdade:** cerca de **9 MB** de memória só com CPU e RAM e **~39 MB** com tudo ligado (temperaturas incluídas). Uso médio de processador abaixo de **0,2%**.
- **Sempre visível:** fica acima de outros apps, inclusive da barra de tarefas, e pode ser arrastado para qualquer lugar.
- **Modo travado:** o mouse atravessa o widget, que não atrapalha o que está por baixo.
- **Personalizável:** escolha as métricas e a ordem, layout horizontal ou vertical, tema claro, escuro ou do sistema, cor de destaque, opacidade, tamanho do texto, °C ou °F e alerta de temperatura.
- **Visual do Windows 11:** janela de configurações no estilo das Configurações do Windows, menu da bandeja escuro com cantos arredondados e ícones Segoe Fluent.
- **Sem telemetria e sem rede automática.** A consulta opcional por atualizações só acessa o GitHub quando você pede.

## Capturas de tela

| Início | Métricas |
|---|---|
| ![Configurações: Início](docs/img/configuracoes-inicio.png) | ![Configurações: Métricas](docs/img/configuracoes-metricas.png) |

| Aparência | Comportamento |
|---|---|
| ![Configurações: Aparência](docs/img/configuracoes-aparencia.png) | ![Configurações: Comportamento](docs/img/configuracoes-comportamento.png) |

## Como usar

1. Na página de [Releases](https://github.com/gidelmarjr-art/InfoTech/releases), baixe:
   - **`InfoTech-<versão>-Setup.exe`** (recomendado): instala em Arquivos de Programas, cria atalho no Menu Iniciar, pode iniciar com o Windows e **oferece instalar o driver PawnIO** para a temperatura da CPU; ou
   - **`InfoTech-<versão>-win-x64.zip`**: versão portátil, é só extrair e abrir o `InfoTech.exe`.

   Nos dois casos não é preciso instalar o .NET: ele já vem embutido.
2. O widget aparece no canto superior direito. Arraste para onde quiser.
3. Clique com o botão direito no widget ou no ícone da bandeja para abrir o menu: ocultar, travar posição, sempre visível, **Configurações** e sair.

> **Aviso do SmartScreen:** o app ainda não tem assinatura digital, então na primeira vez o Windows pode mostrar
> "O Windows protegeu o computador". Clique em **Mais informações → Executar assim mesmo**.

### Linux e macOS (v2.0)

Os pacotes Unix são autocontidos e não alteram o sistema. No Linux x64, extraia o `.tar.gz` e execute
`./InfoTech`; o arquivo `InfoTech.desktop` é opcional para integrar o lançador ao desktop. No macOS Apple
Silicon, extraia o `.zip` e abra `InfoTech.app`. CPU e RAM têm leitura nativa; GPU, temperaturas e funções
que dependem do compositor/permissões exibem indisponibilidade explicada, sem dados simulados.

Veja os comandos de publicação, checksums, assinatura e validação da Release em
[docs/RELEASE_V2.md](docs/RELEASE_V2.md).

### Temperatura da CPU

Ler a temperatura do processador exige acesso direto ao hardware. Para isso:

1. Instale o driver **[PawnIO](https://pawnio.eu)** (usado pela LibreHardwareMonitor). Pelo instalador do InfoTech, basta deixar marcada a opção "Instalar o driver PawnIO": ele baixa o instalador oficial do autor e o executa.
2. No menu da bandeja, use **Reiniciar como administrador**, ou ligue **Configurações → Comportamento → Iniciar como administrador** para já abrir assim junto com o Windows.

Sem isso, o widget mostra `—` no lugar da temperatura da CPU; todo o resto funciona normalmente. A temperatura da GPU, em geral, não precisa de administrador.

## Como funciona (e por que é leve)

| Decisão | Por quê |
|---|---|
| C# + **.NET 10** + **Windows Forms**, desenho direto com GDI | Bem mais leve que WPF ou qualquer coisa com engine web |
| CPU e RAM por chamadas nativas (`GetSystemTimes`, `GlobalMemoryStatusEx`) | Custo quase zero, sem administrador |
| GPU % pelos contadores "GPU Engine" do Windows (PDH) | Mesmo critério do Gerenciador de Tarefas, sem carregar biblioteca extra |
| **LibreHardwareMonitor só sob demanda** | Só entra na memória se alguma temperatura estiver ligada, e só com CPU/GPU habilitados |
| Janela de configurações em **processo separado** | Ao fechar, a memória volta inteira para o Windows; o widget nunca cresce |
| Redesenho só quando um valor muda; nada alocado no laço de 1 s | CPU perto de zero e memória estável |
| GC não concorrente e `InvariantGlobalization` | Menos threads e menos dados carregados |

Detalhes, requisitos e todas as decisões estão em [`docs/PROJETO.md`](docs/PROJETO.md); o histórico com as medições de memória está em [`docs/PROGRESSO.md`](docs/PROGRESSO.md).

## Compilar a partir do código

Requisitos: Windows 10/11 x64 e o [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/gidelmarjr-art/InfoTech.git
cd InfoTech
dotnet build -c Release
dotnet run --project src/InfoTech                  # widget
dotnet run --project src/InfoTech -- --settings    # janela de configurações
```

Gerar o `.exe` único, o zip e o instalador (saem em `publish/`; o instalador precisa do [Inno Setup 6](https://jrsoftware.org/isinfo.php)):

```powershell
powershell -ExecutionPolicy Bypass -File tools/publicar.ps1
```

Para habilitar o download guiado pelo app em uma Release, publique também o arquivo
`InfoTech-<versão>-Setup.exe.sha256` gerado ao lado do instalador. O InfoTech só abre o instalador
baixado quando o SHA-256 confere.

## Testes automatizados

Os testes de auditoria do fluxo de atualização não acessam a rede nem abrem instaladores reais:

```powershell
dotnet test -c Release
```

Eles simulam respostas do GitHub, conferem a origem dos assets, a validação SHA-256, cancelamento e
limpeza de arquivos temporários em caso de falha.

## Estrutura

```
src/InfoTech/
├─ Program.cs          modo widget ou --settings
├─ OverlayForm.cs      o widget
├─ TrayController.cs   ícone e menu da bandeja
├─ Rendering/          desenho do widget (também usado na prévia)
├─ Sensors/            CPU, RAM, GPU e temperaturas
├─ Settings/           settings.json, recarga em tempo real, inicialização com o Windows
├─ SettingsWindow/     janela de configurações
├─ Ui/                 ícones, menu da bandeja, logo
└─ Native/             chamadas à API do Windows
installer/             instalador (Inno Setup)
tools/                 gerar-icone.ps1, publicar.ps1, teste de runtime
docs/                  especificação e progresso
```

## Créditos

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0): leitura de temperaturas.
- [PawnIO](https://pawnio.eu): driver de acesso ao hardware usado para a temperatura da CPU.
- Ícones: fonte Segoe Fluent Icons, que já vem no Windows 11.

---

Projeto pessoal e de portfólio de [Gidelmar Júnior](https://github.com/gidelmarjr-art), desenvolvido com a ajuda de agentes de IA (Claude e Codex).
