param([string]$Tag)
$ErrorActionPreference='Stop'
$dev=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$root=(Resolve-Path (Join-Path $dev '..')).Path
$version=([xml](Get-Content (Join-Path $dev 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
if ($Tag -and $Tag -ne "v$version") { throw "A tag precisa ser v$version." }
$dist=Join-Path $root 'dist'
$cache=Join-Path $root '.deps'
$publish=Join-Path $cache ('stage-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $dist,$cache | Out-Null
try {
    & (Join-Path $PSScriptRoot 'build.ps1') -Publish -Destination $publish
    $archive=Join-Path $cache 'innosetup-6.4.3.exe'
    if (!(Test-Path $archive)) {
        foreach ($attempt in 1..3) {
            try {
                Invoke-WebRequest 'https://github.com/jrsoftware/issrc/releases/download/is-6_4_3/innosetup-6.4.3.exe' -OutFile "$archive.download"
                Move-Item -LiteralPath "$archive.download" -Destination $archive -Force
                break
            } catch { if ($attempt -eq 3) { throw }; Start-Sleep -Seconds 2 }
        }
    }
    if ((Get-FileHash $archive).Hash -ne 'f3c42116542c4cc57263c5ba6c4feabfc49fe771f2f98a79d2f7628b8762723b') { throw 'Hash do Inno Setup inválido.' }
    $inno=Join-Path $cache 'inno'
    $compiler=Join-Path $inno 'ISCC.exe'
    $compilerSetup=Start-Process -FilePath $archive -ArgumentList "/VERYSILENT /CURRENTUSER /NORESTART /NOICONS /DIR=`"$inno`"" -PassThru -Wait -WindowStyle Hidden
    if($compilerSetup.ExitCode){ throw 'Falha ao preparar Inno Setup.' }
    & $compiler /Q "/DAppVersion=$version" "/DDistDir=$dist" "/DPublishDir=$publish" (Join-Path $dev 'installer/GamepadBridge.iss')
    if($LASTEXITCODE){throw 'Falha ao gerar instalador.'}
    $setup=Join-Path $dist 'GamepadBridge-Setup.exe'
    ((Get-FileHash $setup).Hash.ToLowerInvariant()+'  GamepadBridge-Setup.exe') | Set-Content (Join-Path $dist 'SHA256SUMS.txt') -Encoding ascii
    Copy-Item (Join-Path $root 'CHANGELOG.md') $dist -Force
} finally {
    $stagePath=[IO.Path]::GetFullPath($publish)
    if ($stagePath.StartsWith($cache+[IO.Path]::DirectorySeparatorChar) -and (Split-Path $stagePath -Leaf) -match '^stage-[a-f0-9]{32}$' -and (Test-Path -LiteralPath $stagePath)) {
        Remove-Item -LiteralPath $stagePath -Recurse -Force
    }
}
