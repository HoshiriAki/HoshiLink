$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../work/Portable Test/Dependencies"
function Invoke-Link([string[]]$words) {
    $result = & .\LinkHost.exe @words
    if ($LASTEXITCODE) { throw "Host failed $result" }
    $result | ConvertFrom-Json
}
try {
    $s=Invoke-Link @('status')
    if($s.State -ne 'Idle'){throw 'pipe startup'}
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
        Get-Content activation.log
        if(!(Select-String -Path activation.log -SimpleMatch 'PMv2=True')){throw 'DPI awareness'}
        if(!(Test-Path en-US/Microsoft.ui.xaml.dll.mui)){throw 'Language not found'}
        if(!(Select-String -Path activation.log -SimpleMatch 'WinUI TitleBar=True')){throw 'TitleBar not loaded'}
        for($k=0;$k -lt 40;$k++){
            if(Select-String -Path activation.log -SimpleMatch 'Dashboard synced'){break}
            Start-Sleep -Milliseconds 250
        }
        if($k -eq 40){Get-Content activation.log;throw 'dashboard sync timeout'}
        "PASS dashboard device refresh and Host state"
        "PASS WinUI TitleBar"
        "PASS portable launcher, language, WinUI native window and PerMonitorV2"
        $null=$ui.CloseMainWindow()
        if(!$ui.WaitForExit(8000)){throw 'window close timeout'}
        if((Invoke-Link @('status')).State -ne 'Idle'){throw 'Host after UI'}
    } finally { if(!$ui.HasExited){$ui.Kill()} }
    "PASS named pipe and Host"
} finally { .\LinkHost.exe quit }
