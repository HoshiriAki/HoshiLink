$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../dist"
if(!(Test-Path "$env:SystemRoot/System32/mfsensorgroup.dll")){
    'UNAVAILABLE · MF virtual camera service DLL absent' >> $env:GITHUB_STEP_SUMMARY
    exit 0
}
# Ephemeral hosted image only. Do not change any existing registration.
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Hosted runners only'}
$d="$env:ProgramFiles\ScrcpyMF52"
$f="$env:ProgramData\ScrcpyMF52-Frames"
$k='HKLM:\SOFTWARE\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}'
foreach($i in @($d,$f,$k)){if(Test-Path $i){throw 'Existing camera setup'}}
try {
    New-Item -Type Directory $d,$f | Out-Null
    Copy-Item ScrcpySource.dll $d
    $null=New-Item "$k\InprocServer32" -Force -Value "$d\ScrcpySource.dll"
    Set-ItemProperty "$k\InprocServer32" -Name ThreadingModel -Value Both
    .\LinkHost.exe start pattern
    Start-Sleep 3
    $s=.\LinkHost.exe status camera | ConvertFrom-Json
    if($s.State -ne 'Pattern'){throw "Pattern unavailable on runner · $($s.Detail)"}
    .\Probe.exe
    if($LASTEXITCODE){throw 'MF reader failed'}
    'PASS · MF dynamic pattern and 60 frames' >> $env:GITHUB_STEP_SUMMARY
} finally {
    .\LinkHost.exe quit
    Remove-Item $k -Recurse -ErrorAction Continue
    Remove-Item "$d\ScrcpySource.dll" -ErrorAction Continue
    foreach($dir in @($d,$f)){if((Test-Path $dir) -and !(Get-ChildItem $dir)){Remove-Item $dir}}
}
