# Publicação da InfoTech v2.0

Este guia descreve a Release multiplataforma. A tag só deve ser criada depois de todos os itens de validação manual abaixo serem concluídos.

## Artefatos gerados

| Plataforma | Arquivo publicado | Conteúdo |
|---|---|---|
| Windows x64 | `InfoTech-<versão>-Setup.exe`, `InfoTech-<versão>-win-x64.zip` e checksums correspondentes | instalador Inno Setup e executável portátil autocontido |
| Linux x64 | `InfoTech-<versão>-linux-x64.tar.gz` | executável autocontido `InfoTech` e lançador `InfoTech.desktop` |
| macOS Apple Silicon | `InfoTech-<versão>-osx-arm64.zip` | `InfoTech.app` autocontido para teste e distribuição após assinatura |

Todo arquivo de distribuição é acompanhado por um `.sha256`. A soma é publicada para conferência manual; o atualizador guiado do Windows também exige o checksum do instalador.

Os nomes dos assets Windows são parte do contrato de atualização: publique sempre `InfoTech-<versão>-Setup.exe` e `InfoTech-<versão>-Setup.exe.sha256` na mesma tag. O app encontra a tag pelo feed público de Releases e forma os links desses dois arquivos sem depender da API REST do GitHub.

Os arquivos Linux e macOS devem ser publicados a partir dos runners nativos do workflow. No Windows, os scripts conseguem validar o publish cruzado e a estrutura dos arquivos, mas não preservam de forma confiável os atributos executáveis Unix do `.tar.gz` nem do `.app` compactado.

## Validação antes da tag

1. Execute `dotnet build InfoTech.sln -c Release` e `dotnet test tests/InfoTech.Tests/InfoTech.Tests.csproj -c Release` no Windows.
2. No Ubuntu 26.04 GNOME/Wayland, execute `./InfoTech --settings` e `./InfoTech` a partir do pacote Linux. Confirme CPU/RAM, menu do botão direito, abertura/fechamento das Configurações, atualização de preferências e estados indisponíveis honestos.
3. Registre CPU em repouso e memória privada/residente do widget no Windows e Linux, após pelo menos cinco minutos. Compare com as metas do projeto; não use valores cosméticos de limpeza de working set.
4. Em Apple Silicon, extraia o `.zip`, execute `open InfoTech.app`, confirme CPU/RAM, ausência honesta de GPU/temperaturas e que não há processo órfão após fechar.
5. No macOS de distribuição, assine e notarize o `.app` com um Apple Developer ID antes de entregar a usuários. A automação não possui e não deve receber certificados ou senhas no repositório.
6. Verifique manualmente cada SHA-256 publicado e a instalação/desinstalação do Setup Windows.

## Publicação local

```powershell
# Windows x64: exe único, zip, Setup e checksum
powershell -ExecutionPolicy Bypass -File tools/publicar.ps1

# Linux x64: .tar.gz e checksum
powershell -ExecutionPolicy Bypass -File tools/publicar-linux.ps1 -Architecture x64

# macOS: InfoTech.app, .zip e checksum
powershell -ExecutionPolicy Bypass -File tools/publicar-macos.ps1 -Architecture arm64
```

No Linux, extraia o arquivo e execute `./InfoTech`. O `InfoTech.desktop` é fornecido como lançador opcional; copie-o para `~/.local/share/applications/` somente se desejar integrá-lo ao menu do desktop.

## Publicação automatizada

O workflow `Release multiplataforma` monta os três pacotes, publica checksums e cria/atualiza a Release do GitHub quando recebe uma tag `v*`. O job de publicação faz checkout completo da tag antes de chamar `gh release create --generate-notes`; isso é obrigatório para que o GitHub CLI gere as notas a partir do repositório local.

```powershell
git checkout main
git pull --ff-only
git tag -a v2.0.1 -m "InfoTech v2.0.1"
git push origin v2.0.1
```

Ele instala o Inno Setup somente no runner Windows para preservar o instalador atual. O pipeline não assina o Windows nem notariza o macOS: esses são os únicos passos deliberadamente externos, pois dependem de credenciais do proprietário e validação nos sistemas reais.
