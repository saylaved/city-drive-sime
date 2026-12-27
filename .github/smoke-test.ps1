# Starts the built game, presses real keys and checks that the car reacts.
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Keys2 {
    [DllImport("user32.dll")] public static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
}
'@

$shots = New-Item -ItemType Directory -Force 'shots'
$log = Join-Path $PWD 'player.log'

function Send-Key([char]$key, [double]$seconds) {
    $code = [byte][char]::ToUpper($key)
    $scan = [byte][Keys2]::MapVirtualKey($code, 0)
    [Keys2]::keybd_event($code, $scan, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds ($seconds * 1000)
    [Keys2]::keybd_event($code, $scan, 2, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 700
}

function Save-Shot([string]$name) {
    $area = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $image = New-Object System.Drawing.Bitmap $area.Width, $area.Height
    $canvas = [System.Drawing.Graphics]::FromImage($image)
    $canvas.CopyFromScreen($area.Location, [System.Drawing.Point]::Empty, $area.Size)
    $image.Save((Join-Path $shots "$name.png"))
    $canvas.Dispose(); $image.Dispose()
}

function Read-Telemetry {
    Get-Content $log -ErrorAction SilentlyContinue | Where-Object { $_ -match '^TELEMETRY speed=([\d.]+) gear=(-?\d+) .* z=(-?[\d.]+) frames=(\d+) sounds=(.*)$' } | ForEach-Object {
        [pscustomobject]@{ Speed = [double]$Matches[1]; Gear = [int]$Matches[2]; Z = [double]$Matches[3]; Frames = [int]$Matches[4]; Sounds = $Matches[5] }
    }
}

$exe = Get-ChildItem 'game' -Recurse -Filter '*.exe' | Where-Object { $_.Name -notmatch 'CrashHandler' } | Select-Object -First 1
$game = Start-Process $exe.FullName -PassThru -ArgumentList '-telemetry', '-logFile', "`"$log`"", '-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '540', '-force-d3d11'
for ($i = 0; $i -lt 120 -and -not (Read-Telemetry); $i++) { Start-Sleep -Seconds 1 }
Start-Sleep -Seconds 5
$game.Refresh()
[void][Keys2]::SetForegroundWindow($game.MainWindowHandle)
Start-Sleep -Seconds 1

Save-Shot '1-start'
$start = @(Read-Telemetry).Count
Send-Key 'W' 6
Save-Shot '2-driving'
$drive = @(Read-Telemetry | Select-Object -Skip $start)
Send-Key 'S' 5
$count = @(Read-Telemetry).Count
Send-Key 'S' 5
$reverse = @(Read-Telemetry | Select-Object -Skip $count)
Send-Key 'G' 0.3
Send-Key 'C' 0.2
Start-Sleep -Seconds 2
Save-Shot '3-outside'
Send-Key 'N' 0.2
Start-Sleep -Seconds 3
Save-Shot '4-night'

$alive = -not $game.HasExited
if ($alive) { $game.Kill() }
$top = ($drive | Measure-Object Speed -Maximum).Maximum
$back = ($reverse | Measure-Object Gear -Minimum).Minimum
$sounds = (Read-Telemetry | ForEach-Object { $_.Sounds -split ',' } | Where-Object { $_ } | Sort-Object -Unique) -join ', '
$errors = @(Get-Content $log -ErrorAction SilentlyContinue | Where-Object { $_ -match 'Exception|^Error' } | Select-Object -Unique -First 5) -join ' | '
$passed = $alive -and $top -gt 10 -and $back -eq -1 -and -not $errors
$level = if ($passed) { 'notice' } else { 'error' }
Write-Output "::$level title=Game check::running $alive, W top speed $top km/h, gear after S $back, sounds: $sounds, errors: $errors"
if (-not $passed) { exit 1 }
