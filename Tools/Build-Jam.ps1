[CmdletBinding()]
param(
    [switch]$WebGL,
    [switch]$Development,
    [string]$UnityEditorPath = 'C:\Program Files\Unity\Hub\Editor\6000.3.11f1\Editor\Unity.exe'
)

# Jam build without opening the editor: same as Tools > Hadebameyi > Build in Unity.
# Output: Builds\Jam\<Product>_<version>_<Windows|WebGL>.zip (ready for itch.io).
# Usage: powershell -NoProfile -File .\Tools\Build-Jam.ps1 [-WebGL] [-Development]

$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not (Test-Path -LiteralPath $UnityEditorPath -PathType Leaf)) { throw "Unity bulunamadı: $UnityEditorPath" }

# Unity keeps Temp\UnityLockfile open while the project is loaded; a batch build would fail then.
$lockPath = Join-Path $projectRoot 'Temp\UnityLockfile'
if (Test-Path -LiteralPath $lockPath -PathType Leaf) {
    $lockHandle = $null
    try { $lockHandle = [IO.File]::Open($lockPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None) }
    catch [IO.IOException] { throw 'Proje Unity''de açık. Kaydedip Unity''yi kapat ya da build''i editörden al (Tools > Hadebameyi > Build).' }
    finally { if ($null -ne $lockHandle) { $lockHandle.Dispose() } }
}

$logFolder = Join-Path $projectRoot 'Logs\JamBuild'
[IO.Directory]::CreateDirectory($logFolder) | Out-Null
$logPath = Join-Path $logFolder ('build-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '.log')
$arguments = @('-batchmode', '-quit', '-projectPath', ('"' + $projectRoot + '"'), '-executeMethod', 'JamKitBuild.BuildFromCommandLine', '-logFile', ('"' + $logPath + '"'))
if ($WebGL) { $arguments += '-jamWebGL' }
if ($Development) { $arguments += '-jamDevelopment' }

$process = $null
try {
    Write-Output ("Build başlıyor: " + $(if ($WebGL) { 'WebGL' } else { 'Windows' }) + ". Log: $logPath")
    $process = Start-Process -FilePath $UnityEditorPath -ArgumentList $arguments -WorkingDirectory $projectRoot -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Unity build kodu $($process.ExitCode) ile bitti. Log: $logPath" }
}
finally {
    if ($null -ne $process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
        $process.WaitForExit()
    }
}
Select-String -Path $logPath -Pattern 'JAMKIT_BUILD_(READY|FAILED).*' | ForEach-Object { $_.Matches[0].Value }
