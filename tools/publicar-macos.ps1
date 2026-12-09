[CmdletBinding()]
param(
    [ValidateSet('arm64', 'x64')]
    [string]$Architecture = 'arm64'
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $projectRoot 'src/InfoTech.Desktop/InfoTech.Desktop.csproj'
$version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Versão não encontrada no InfoTech.Desktop.csproj.' }
$rid = "osx-$Architecture"
$publishDirectory = Join-Path $projectRoot "publish/$rid"
$appDirectory = Join-Path $publishDirectory 'InfoTech.app'
$macOsDirectory = Join-Path $appDirectory 'Contents/MacOS'
$resourcesDirectory = Join-Path $appDirectory 'Contents/Resources'
$archive = Join-Path $projectRoot "publish/InfoTech-$version-$rid.zip"
$checksum = "$archive.sha256"

dotnet publish $project `
    -c Release `
    -r $rid `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:DebugType=none `
    -o $publishDirectory

if ($LASTEXITCODE -ne 0) {
    throw "A publicação $rid falhou."
}

if (Test-Path -LiteralPath $appDirectory) {
    Remove-Item -LiteralPath $appDirectory -Recurse -Force
}

New-Item -ItemType Directory -Path $macOsDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $resourcesDirectory -Force | Out-Null
Get-ChildItem -LiteralPath $publishDirectory -File | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination $macOsDirectory -Force
}
Move-Item -LiteralPath (Join-Path $macOsDirectory 'InfoTech.Desktop') -Destination (Join-Path $macOsDirectory 'InfoTech') -Force

$infoPlist = @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key>
  <string>InfoTech</string>
  <key>CFBundleDisplayName</key>
  <string>InfoTech</string>
  <key>CFBundleIdentifier</key>
  <string>com.infotech.widget</string>
  <key>CFBundleVersion</key>
  <string>$version</string>
  <key>CFBundleShortVersionString</key>
  <string>$version</string>
  <key>CFBundleExecutable</key>
  <string>InfoTech</string>
  <key>LSUIElement</key>
  <true/>
</dict>
</plist>
"@

Set-Content -LiteralPath (Join-Path $appDirectory 'Contents/Info.plist') -Value $infoPlist -NoNewline
if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive -Force }
if ($IsMacOS) {
    Push-Location $publishDirectory
    try {
        & /usr/bin/ditto -c -k --sequesterRsrc --keepParent 'InfoTech.app' $archive
        if ($LASTEXITCODE -ne 0) { throw 'Não foi possível compactar o InfoTech.app com ditto.' }
    }
    finally {
        Pop-Location
    }
}
else {
    Compress-Archive -LiteralPath $appDirectory -DestinationPath $archive -Force
    Write-Warning 'Fora do macOS, o .zip serve apenas para inspeção estrutural: gere o artefato distribuível no runner macOS, que preserva permissões do InfoTech.app.'
}
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath $checksum -Value "$hash  $(Split-Path $archive -Leaf)" -NoNewline -Encoding ascii
Write-Host "Pacote macOS criado em: $appDirectory"
Write-Host "Arquivo para distribuição: $archive"
Write-Host "SHA-256: $checksum"
Write-Host 'No Mac, assine/notarize antes de distribuir e valide abrindo com: open InfoTech.app'
