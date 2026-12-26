$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
foreach ($line in Get-Content Tools/SHA256SUMS) {
    $hash,$name=$line -split '  ',2
    if ((Get-FileHash -LiteralPath $name).Hash -ne $hash) {throw "File mismatch: $name"}
}
"PASS hashes"
Set-Location Dependencies
function Invoke-Link([string[]]$Words) {
    $out = & .\LinkHost.exe @Words
    if ($LASTEXITCODE -gt 1) {throw "CLI failed $out"}
    $out | ConvertFrom-Json
}
$before=Invoke-Link @('status','camera')
if($before.State -notin 'Idle','Failed'){throw 'Close existing capture before testing.'}
try {
    $s=Invoke-Link @('start','pattern')
    if ($s.State -ne 'Pattern'){throw 'Pattern did not start'}
    Start-Sleep -Seconds 2
    $p=Start-Process -FilePath "$PWD\Probe.exe" -PassThru -NoNewWindow
    if(!$p.WaitForExit(15000)){$p.Kill();throw 'Probe timeout'}
    if($p.ExitCode -ne 0){throw "Probe exit $($p.ExitCode)"}
    foreach ($fmt in 'NV12','YUY2') {
        $p=Start-Process -FilePath "$PWD\Probe.exe" -ArgumentList $fmt -PassThru -NoNewWindow
        if(!$p.WaitForExit(15000)){$p.Kill();throw "Timeout $fmt"}
        if($p.ExitCode -ne 0){throw "Custom 720p30 $fmt exit $($p.ExitCode)"}
    }
    $s2=Invoke-Link @('status','camera')
    if($s2.Generation -ne $s.Generation -or $s2.State -ne 'Pattern'){throw 'Session changed'}
    "PASS CLI, host, moving MF frames"
} finally {
    if($s -and $s.State -eq 'Pattern'){Invoke-Link @('stop','camera') | Out-Host}
}
