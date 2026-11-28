# Gera o InfoTech para distribuir: um único InfoTech.exe com o .NET embutido (não exige instalar nada)
# e um zip pronto para compartilhar em publish/InfoTech-win-x64.zip.
# Uso (na raiz do repositório):  powershell -ExecutionPolicy Bypass -File tools/publicar.ps1
#
# Sem compressão de propósito: com EnableCompressionInSingleFile o .exe cai de ~107 para ~49 MB,
# mas a memória privada do widget DOBRA (39 -> 81 MB, medido em 28/11/2026), porque o código é
# descompactado na memória ao abrir. O zip já reduz o download para ~44 MB.

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$saida = Join-Path $raiz 'publish\InfoTech'
$zip = Join-Path $raiz 'publish\InfoTech-win-x64.zip'

if (Test-Path $saida) { Remove-Item $saida -Recurse -Force }

dotnet publish (Join-Path $raiz 'src\InfoTech') -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=false -p:DebugType=none -o $saida
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish falhou.' }

Compress-Archive -Path (Join-Path $saida 'InfoTech.exe') -DestinationPath $zip -Force

$exe = Get-Item (Join-Path $saida 'InfoTech.exe')
"InfoTech.exe: {0:N1} MB -> {1}" -f ($exe.Length / 1MB), $exe.FullName
"Zip para compartilhar: {0:N1} MB -> {1}" -f ((Get-Item $zip).Length / 1MB), $zip
