$ErrorActionPreference = 'Stop'
$target = Join-Path $env:LOCALAPPDATA 'Programs\Gamepad Bridge'
$legacyExe = Join-Path $target 'GamepadBridge.exe'
$previousExe = Join-Path $target 'App\GamepadBridge.exe'
$previous3D = Join-Path $target 'App-3D\GamepadBridge.exe'
$target = Join-Path $target 'Studio'
$exe = Join-Path $target 'GamepadBridge.exe'
$desktop = [Environment]::GetFolderPath('DesktopDirectory')
if (!(Test-Path -LiteralPath $desktop -PathType Container)) { throw 'Área de trabalho indisponível.' }
$link = Join-Path $desktop 'Gamepad Bridge.lnk'
$shell = New-Object -ComObject WScript.Shell
if ((Test-Path -LiteralPath $link) -and $shell.CreateShortcut($link).TargetPath -notin @($exe,$legacyExe,$previousExe,$previous3D)) {
    throw 'Já existe um atalho Gamepad Bridge apontando para outro programa.'
}
if (Get-Process -Name GamepadBridge -ErrorAction SilentlyContinue | Where-Object Path -eq $exe) {
    throw 'Feche o programa pela bandeja antes de atualizar.'
}

$publish = Join-Path $PSScriptRoot 'publish'
& (Join-Path $PSScriptRoot 'build.ps1') -Publish -Destination $publish
New-Item -ItemType Directory -Force -Path $target | Out-Null
Copy-Item -Path (Join-Path $publish '*') -Destination $target -Recurse -Force

$shortcut = $shell.CreateShortcut($link)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $target
$shortcut.Description = 'Diagnóstico e mapeamento do controle USB DragonRise'
$shortcut.IconLocation = "$exe,0"
$shortcut.Save()
Write-Output "Atalho criado em $link"

$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$existing = (Get-ItemProperty -Path $runKey -ErrorAction SilentlyContinue).GamepadBridge
if ($existing -in @(('"{0}" --tray' -f $legacyExe),('"{0}" --tray' -f $previousExe),('"{0}" --tray' -f $previous3D))) {
    Set-ItemProperty -Path $runKey -Name GamepadBridge -Value ('"{0}" --tray' -f $exe)
}

