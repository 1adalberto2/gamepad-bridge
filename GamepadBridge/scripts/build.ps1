param([switch]$Publish, [string]$Destination = (Join-Path $PSScriptRoot '../../publish'))
$ErrorActionPreference = 'Stop'

function Get-Dependency($name, $url, $sha, $folder, $required) {
    $archive = Join-Path $deps $name
    if (!(Test-Path -LiteralPath $archive)) {
        $download = "$archive.download"
        foreach ($attempt in 1..3) {
            try { Invoke-WebRequest -Uri $url -OutFile $download; break }
            catch { if ($attempt -eq 3) { throw }; Start-Sleep -Seconds 2 }
        }
        Move-Item -LiteralPath $download -Destination $archive -Force
    }
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $sha) {
        throw "SHA-256 inesperado: $archive"
    }
    $unpacked = Join-Path $deps $folder
    Expand-Archive -LiteralPath $archive -DestinationPath $unpacked -Force
    if (!(Test-Path -LiteralPath (Join-Path $unpacked $required))) {
        throw "Arquivo esperado ausente em $unpacked"
    }
}

$deps = Join-Path $PSScriptRoot '../../.deps'
New-Item -ItemType Directory -Force -Path $deps | Out-Null
Get-Dependency 'SDL3-3.4.22-win32-x64.zip' 'https://github.com/libsdl-org/SDL/releases/download/release-3.4.22/SDL3-3.4.22-win32-x64.zip' '274a51d063f1e66dc4a529af80e52e5f9de382be3f045b84f0560d76b277f417' 'sdl' 'SDL3.dll'
Get-Dependency 'HIDMaestro-v2.4.2.zip' 'https://github.com/hifihedgehog/HIDMaestro/releases/download/v2.4.2/HIDMaestro-v2.4.2.zip' '3ad70c8e93a8984eb340faab3cbc72549432971cb8677b9c5eae5faa51a15f36' 'hm' 'HIDMaestro.Core.dll'

dotnet build (Join-Path $PSScriptRoot '../GamepadBridge.slnx') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Falha no build.' }
dotnet test (Join-Path $PSScriptRoot '../tests/GamepadBridge.Tests') -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw 'Falha nos testes.' }
if ($Publish) {
    dotnet publish (Join-Path $PSScriptRoot '../src/GamepadBridge') -c Release -r win-x64 --self-contained -o $Destination
    if ($LASTEXITCODE -ne 0) { throw 'Falha na publicação.' }
}
