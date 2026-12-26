param([ValidateRange(1,120)][int]$Minutes=30)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../Dependencies"
function Read-State {
    $json = & .\LinkHost.exe status
    if(!$json){throw 'No response from Host'}
    $json | ConvertFrom-Json
}
$x=Read-State
if($x.Camera.State -ne 'Live' -or $x.Mic.State -ne 'Audio'){throw 'Start the camera and the microphone first.'}
$folder=Join-Path $env:LOCALAPPDATA 'HoshiLink\Checks'
$null=New-Item -Type Directory -Force $folder
$log=Join-Path $folder ("dual-"+(Get-Date -Format yyyyMMdd-HHmmss)+'.csv')
$timer=[Diagnostics.Stopwatch]::StartNew()
$bad=0
$rows=0
$last=$null
do {
    $sec=[math]::Round($timer.Elapsed.TotalSeconds,2)
    $c=$x.Camera
    $m=$x.Mic
    if(!$c -or !$m -or ($c.State -eq 'Idle' -and $m.State -eq 'Idle')){break}
    $progress=(!$last -or ($last.Camera.Detail -ne $c.Detail -and $last.Mic.Detail -ne $m.Detail))
    if($c.State -ne 'Live' -or $m.State -ne 'Audio' -or !$progress){$bad++}
    [pscustomobject]@{seconds=$sec;camera=$c.State;cameraGeneration=$c.Generation;cameraAttempt=$c.Attempt;cameraInfo=$c.Detail;mic=$m.State;micGeneration=$m.Generation;micAttempt=$m.Attempt;micInfo=$m.Detail;bothChanged=$progress} |
        Export-Csv -Path $log -NoTypeInformation -Append -Encoding UTF8
    $rows++
    if(($rows%15) -eq 1){"$sec s  camera=$($c.State)  mic=$($m.State)  flagged=$bad"}
    if($sec -ge 60*$Minutes){break}
    $last=$x
    Start-Sleep 2
    $x=Read-State
} while($true)
"Samples=$rows  flagged=$bad  seconds=$sec  log=$log"
'Status snapshots only. Review endpoint playback, image and interruptions separately.'
if($sec -lt 60*$Minutes -or $bad){exit 1}
