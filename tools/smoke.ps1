$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../dist"
function Invoke-Link([string[]]$words) {
    $result = & .\LinkHost.exe @words
    if ($LASTEXITCODE) { throw "Host failed $result" }
    $result | ConvertFrom-Json
}
try {
    $s=Invoke-Link @('status')
    if($s.State -ne 'Idle'){throw 'pipe startup'}
    $env:HOSHILINK_UI_TEST="1"
    $ui=Start-Process -FilePath "$PWD/HoshiLink.exe" -PassThru
    try {
        for($i=0;$i -lt 40;$i++){
            Start-Sleep -Milliseconds 500
            $ui.Refresh()
            if($ui.HasExited){if(Test-Path activation.log){Get-Content activation.log};throw "UI exited $($ui.ExitCode)"}
            if($ui.MainWindowHandle -ne 0){break}
        }
        if(!$ui.MainWindowHandle){throw 'no WinUI window'}
        "PASS WinUI native window"
        $null=$ui.CloseMainWindow()
        if(!$ui.WaitForExit(8000)){throw 'window close timeout'}
        if((Invoke-Link @('status')).State -ne 'Idle'){throw 'Host after UI'}
    } finally { if(!$ui.HasExited){$ui.Kill()} }
    "PASS named pipe and Host"
} finally { .\LinkHost.exe quit }

