[CmdletBinding()]
param(
    [ValidateSet('x64', 'arm64')]
    [string]$Architecture = 'x64'
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $projectRoot 'src/InfoTech.Desktop/InfoTech.Desktop.csproj'
$version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Versão não encontrada no InfoTech.Desktop.csproj.' }

$rid = "linux-$Architecture"
$publishRoot = Join-Path $projectRoot 'publish'
$stagingDirectory = Join-Path $publishRoot "InfoTech-$version-$rid"
$archive = Join-Path $publishRoot "InfoTech-$version-$rid.tar.gz"
$checksum = "$archive.sha256"

if (Test-Path -LiteralPath $stagingDirectory) {
    Remove-Item -LiteralPath $stagingDirectory -Recurse -Force
}

dotnet publish $project -c Release -r $rid --self-contained true -p:PublishSingleFile=true -p:DebugType=none -o $stagingDirectory
if ($LASTEXITCODE -ne 0) { throw "A publicação $rid falhou." }

$binary = Join-Path $stagingDirectory 'InfoTech.Desktop'
if (-not (Test-Path -LiteralPath $binary)) { throw 'Executável Linux não encontrado após a publicação.' }
Move-Item -LiteralPath $binary -Destination (Join-Path $stagingDirectory 'InfoTech') -Force

$desktopEntry = @'
[Desktop Entry]
Type=Application
Name=InfoTech
Comment=Widget leve de CPU, GPU e RAM
Exec=InfoTech
Terminal=false
Categories=System;Utility;
'@
Set-Content -LiteralPath (Join-Path $stagingDirectory 'InfoTech.desktop') -Value $desktopEntry -NoNewline -Encoding utf8

if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive -Force }
& tar -czf $archive -C $publishRoot (Split-Path -Leaf $stagingDirectory)
if ($LASTEXITCODE -ne 0) { throw 'Não foi possível criar o arquivo .tar.gz.' }

$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath $checksum -Value "$hash  $(Split-Path $archive -Leaf)" -NoNewline -Encoding ascii
Write-Host "Pacote Linux criado em: $archive"
Write-Host "SHA-256: $checksum"
if ($IsWindows) {
    Write-Warning 'No Windows, o .tar.gz serve apenas para inspeção estrutural: gere o artefato distribuível no runner Linux, que preserva o bit executável do InfoTech.'
}
