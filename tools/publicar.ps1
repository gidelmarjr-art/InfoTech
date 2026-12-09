# Gera o InfoTech para distribuir, na pasta publish/:
#   InfoTech-<versão>\InfoTech.exe     app em um único .exe, com o .NET embutido (não exige instalar nada)
#   InfoTech-<versão>-win-x64.zip      o mesmo .exe compactado, para compartilhar
#   InfoTech-<versão>-win-x64.zip.sha256 checksum do pacote portátil
#   InfoTech-<versão>-Setup.exe        instalador (se o Inno Setup 6 estiver instalado): atalhos, desinstalação
#                                      e opção de baixar/instalar o driver PawnIO (temperatura da CPU)
#   InfoTech-<versão>-Setup.exe.sha256 checksum para a atualização guiada conferir o instalador
# Uso (na raiz do repositório):  powershell -ExecutionPolicy Bypass -File tools/publicar.ps1
#
# Sem compressão do .exe de propósito: com EnableCompressionInSingleFile ele cai de ~107 para ~49 MB,
# mas a memória privada do widget DOBRA (39 -> 81 MB, medido em 28/11/2026). O zip e o instalador já comprimem.
# Pastas com a versão no nome: uma versão aberta (em uso) não impede gerar a próxima.

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$projeto = Join-Path $raiz 'src\InfoTech\InfoTech.csproj'
$versao = ([xml](Get-Content $projeto -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $versao) { throw 'Versão não encontrada no InfoTech.csproj.' }

$publish = Join-Path $raiz 'publish'
$saida = Join-Path $publish "InfoTech-$versao"
$zip = Join-Path $publish "InfoTech-$versao-win-x64.zip"
$zipChecksum = "$zip.sha256"

if (Test-Path $saida) { Remove-Item $saida -Recurse -Force }

dotnet publish (Join-Path $raiz 'src\InfoTech') -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=false -p:DebugType=none -o $saida
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish falhou.' }

$exe = Join-Path $saida 'InfoTech.exe'
Compress-Archive -Path $exe -DestinationPath $zip -Force
$zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath $zipChecksum -Value "$zipHash  $(Split-Path $zip -Leaf)" -NoNewline -Encoding ascii
"InfoTech.exe: {0:N1} MB -> {1}" -f ((Get-Item $exe).Length / 1MB), $exe
"Zip:          {0:N1} MB -> {1}" -f ((Get-Item $zip).Length / 1MB), $zip
"SHA-256:      $zipChecksum"

# Instalador (opcional): precisa do Inno Setup 6 (winget install JRSoftware.InnoSetup).
$iscc = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

if ($iscc) {
    & $iscc /Q "/DAppVersion=$versao" "/DAppExe=$exe" (Join-Path $raiz 'installer\InfoTech.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup falhou ao gerar o instalador.' }
    $setup = Join-Path $publish "InfoTech-$versao-Setup.exe"
    $checksum = "$setup.sha256"
    $hash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content -LiteralPath $checksum -Value "$hash  $(Split-Path $setup -Leaf)" -NoNewline -Encoding ascii
    "Instalador:   {0:N1} MB -> {1}" -f ((Get-Item $setup).Length / 1MB), $setup
    "SHA-256:      $checksum"
} else {
    'Instalador não gerado: Inno Setup 6 não encontrado (winget install JRSoftware.InnoSetup).'
}
