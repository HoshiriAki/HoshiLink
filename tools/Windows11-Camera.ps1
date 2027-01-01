# Run from a standard interactive Windows 11 x64 account on a clean test PC.
$ErrorActionPreference='Stop'
$os=Get-CimInstance Win32_OperatingSystem
if ($os.ProductType -ne 1 -or [int]$os.BuildNumber -lt 22000 -or ![Environment]::Is64BitProcess -or
    ![Environment]::UserInteractive -or ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Use a non-elevated Windows 11 x64 desktop shell. Approve only the MSI prompts.'
}
$root="$env:ProgramFiles\HoshiLink"
$key='HKLM:\SOFTWARE\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}\InprocServer32'
$state='HKLM:\SOFTWARE\HoshiriAki\HoshiLink'
$folder="$env:ProgramData\ScrcpyMF52-Frames"
function Assert-Clean {
    foreach ($p in @($key,$state,$root,$folder,"$env:LOCALAPPDATA\Programs\HoshiLink","$env:ProgramFiles\ScrcpyMF52")) {
        if(Test-Path $p){throw "Existing component or remaining path: $p"}
    }
}
Assert-Clean
if (Get-Process HoshiLink,LinkHost -ErrorAction SilentlyContinue) {throw 'Exit HoshiLink first'}
$msi=Get-Item "$PSScriptRoot\*-win-x64.msi"
if (@($msi).Count -ne 1) {throw 'Expected one MSI'}
foreach($f in @($msi,(Get-Item "$PSScriptRoot\mf-check.ps1"))){
    $line=(Get-FileHash $f.FullName).Hash+'  '+$f.Name
    if ($line -notin (Get-Content "$PSScriptRoot\SHA256SUMS.txt")){throw "Hash mismatch $($f.Name)"}
}
function Install-Step([string]$arg) {
    $proc=Start-Process "$env:SystemRoot\System32\msiexec.exe" -ArgumentList "$arg /qb! /norestart" -Verb RunAs -PassThru -Wait
    if ($proc.ExitCode) { throw "MSI returned $($proc.ExitCode)" }
}
$report=Join-Path $PSScriptRoot ('camera-'+(Get-Date -Format yyyyMMdd-HHmmss)+'.json')
Install-Step ('/i "'+$msi.FullName+'"')
try {
    if(Test-Path $key){throw 'Unexpected camera after default install'}
    $code=[guid]::Parse((Get-Item $state).GetValue('ProductCode')).ToString('B')
    Install-Step "/i $code ADDLOCAL=VirtualCamera"
    & "$PSScriptRoot\mf-check.ps1" -Root $root -Report $report
    Install-Step "/i $code REMOVE=VirtualCamera"
    if ((Test-Path $key) -or (Test-Path $folder)){throw 'Feature removal incomplete'}
    Install-Step "/i $code ADDLOCAL=VirtualCamera"
    & "$PSScriptRoot\mf-check.ps1" -Root $root -Report ($report+'.second.json')
} finally {
    Install-Step ('/x "'+$msi.FullName+'"')
    Assert-Clean
}
Write-Output 'PASS Windows 11 registration, 2 x 60 moving frames, feature removal and complete uninstall'
