# Builds the Bubble Defense debug APK and (optionally) installs it on a running emulator or device.
# Usage:  powershell -File tools\build-android.ps1 [-Install] [-Launch]
# Note: headless Godot does not always exit after an export, so this script waits for the
# "completed" line in the log and then stops the Godot process it started.
param([switch]$Install, [switch]$Launch)

$ErrorActionPreference = 'Stop'
$godot = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono_Microsoft.Winget.Source_8wekyb3d8bbwe\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64_console.exe'
$adb = Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'
$game = Join-Path $PSScriptRoot '..\game' | Resolve-Path
$apk = Join-Path $game 'build\BubbleDefense-debug.apk'
$log = Join-Path $env:TEMP 'bubble-export.log'

Set-Location $game
New-Item -ItemType Directory -Force build | Out-Null

dotnet build BubbleDefense.csproj
if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed' }

if (Test-Path $log) { Remove-Item $log -Force }
$p = Start-Process -FilePath $godot -ArgumentList @('--headless', '--path', '.', '--export-debug', 'Android', 'build/BubbleDefense-debug.apk') `
    -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -NoNewWindow

$deadline = (Get-Date).AddMinutes(15)
while ((Get-Date) -lt $deadline -and -not $p.HasExited) {
    Start-Sleep -Seconds 3
    $text = (Get-Content $log, "$log.err" -Raw -ErrorAction SilentlyContinue) -join "`n"
    if ($text -match 'Project export for preset "Android" (completed|failed)') { break }
}
$text = (Get-Content $log, "$log.err" -Raw -ErrorAction SilentlyContinue) -join "`n"
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }

if ($text -match 'solution file|Project export for preset "Android" failed') { Write-Host $text; throw 'Android export failed' }
Write-Host ("APK: {0} ({1:N1} MB)" -f $apk, ((Get-Item $apk).Length / 1MB))

if ($Install) {
    & $adb install -r $apk
    if ($Launch) { & $adb shell am start -n com.bubbledefense.game/com.godot.game.GodotApp }
}
