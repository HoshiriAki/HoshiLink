param([string]$Root="$PSScriptRoot/../work/Portable Test")
$ErrorActionPreference='Stop'
Push-Location "$Root/Dependencies"
Remove-Item activation.log -ErrorAction SilentlyContinue
function Invoke-Link([string[]]$words) {
    $result = & .\LinkHost.exe @words
    if ($LASTEXITCODE) { throw "Host failed $result" }
    $result | ConvertFrom-Json
}
try {
    $s=Invoke-Link @('status')
    if($s.State -ne 'Idle'){throw 'pipe startup'}
    Start-Sleep -Milliseconds 600
    $h=(Invoke-Link @('health')).Detail | ConvertFrom-Json
    if (!$h.alive -or $h.written -lt 1 -or $h.location -ne 'local'){throw 'Host log not written'}
    if (!(Select-String -LiteralPath "$env:LOCALAPPDATA/HoshiLink/Logs/session.log" -SimpleMatch "run=$($h.run) " -Quiet)){throw 'Stale log'}
    Write-Output 'PASS A042 current host canary on disk'
    $env:HOSHILINK_UI_TEST="1"
    $launcher=Start-Process -FilePath "$PWD/../HoshiLink.exe" -PassThru
    if(!$launcher.WaitForExit(8000) -or $launcher.ExitCode){throw 'Portable launcher failed'}
    Start-Sleep -Milliseconds 500
    $ui=Get-Process -Name HoshiLink | Where-Object Path -eq "$PWD\HoshiLink.exe" | Select-Object -First 1
    if(!$ui){Get-Content activation.log;throw 'UI child not found'}
    try {
        for($i=0;$i -lt 40;$i++){
            Start-Sleep -Milliseconds 500
            $ui.Refresh()
            if($ui.HasExited){if(Test-Path activation.log){Get-Content activation.log};throw "UI exited $($ui.ExitCode)"}
            if($ui.MainWindowHandle -ne 0){break}
        }
        if(!$ui.MainWindowHandle){throw 'no WinUI window'}
        # HWND creation precedes XAML Loaded and the async first device reply.
        for($k=0;$k -lt 80;$k++){
            $log=Get-Content activation.log -Raw
            if($ui.HasExited){$log;throw "UI exited during startup $($ui.ExitCode)"}
            if($log.Contains('WinUI TitleBar=True') -and $log.Contains('Dashboard synced')){break}
            Start-Sleep -Milliseconds 250
        }
        $log
        if ($Root -eq "$env:ProgramFiles\HoshiLink") {
            $expected=Test-Path 'HKLM:\SOFTWARE\HoshiriAki\HoshiLink'
            $registered=$null -ne (Get-ItemPropertyValue 'HKLM:\SOFTWARE\HoshiriAki\HoshiLink' CameraPath -ErrorAction SilentlyContinue)
            if (!$expected -or !$log.Contains("Camera setup MSI=True owned=$registered foreign=False broken=False")) { throw 'Wrong installed camera UI state' }
        }
        if(!$log.Contains('PMv2=True')){throw 'DPI awareness'}
        if(!(Test-Path en-US/Microsoft.ui.xaml.dll.mui)){throw 'Language not found'}
        if(!$log.Contains('WinUI TitleBar=True')){throw 'TitleBar not loaded'}
        if(!$log.Contains('Dashboard synced')){throw 'dashboard sync timeout'}
        if(!$log.Contains('Voice presets OK')){throw 'Preset smoke missing'}
        "PASS A044 voice presets, custom gain and reset"
        "PASS dashboard device refresh and Host state"
        "PASS WinUI TitleBar"
        "PASS portable launcher, language, WinUI native window and PerMonitorV2"
        if ($env:HOSHILINK_LAYOUT_TEST -eq "1") {
            for ($i=0; $i -lt 100; $i++) {
                $log=Get-Content activation.log -Raw
                if ($log.Contains("Layout OK $env:HOSHILINK_TEST_LANG") -or $ui.HasExited) { break }
                Start-Sleep -Milliseconds 200
            }
            $log
            if (!$log.Contains("Layout OK $env:HOSHILINK_TEST_LANG")) { throw "Layout failed" }
        }
        $null=$ui.CloseMainWindow()
        if(!$ui.WaitForExit(8000)){throw 'window close timeout'}
        if((Invoke-Link @('status')).State -ne 'Idle'){throw 'Host after UI'}
    } finally { if(!$ui.HasExited){$ui.Kill()} }
    "PASS named pipe and Host"
} finally { .\LinkHost.exe quit; Remove-Item activation.log -ErrorAction SilentlyContinue; Pop-Location }
