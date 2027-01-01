param([switch]$Fixture)
$ErrorActionPreference = 'Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Requires a disposable hosted image' }
$msi = (Get-Item release/*-win-x64.msi).FullName
$root = "$env:ProgramFiles\HoshiLink"
$shortcut = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'HoshiLink.lnk'
$state='HKLM:\SOFTWARE\HoshiriAki\HoshiLink'
$key='HKLM:\SOFTWARE\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}\InprocServer32'
$frames="$env:ProgramData\ScrcpyMF52-Frames"
$source="$root\Dependencies\ScrcpySource.dll"
foreach ($file in @($root,$shortcut,$key,$frames,$state)) { if(Test-Path $file){throw "Not clean: $file"} }
function Invoke-Installer($mode,$options='',$package=$msi,[switch]$Reject) {
    $log = "$PWD\work\msi-$mode-$([guid]::NewGuid()).log"
    $arg = '/{0} "{1}" /qn /norestart /L*v "{2}" {3}' -f $mode,$package,$log,$options
    $process = Start-Process msiexec.exe -ArgumentList $arg -Wait -PassThru
    if ($Reject -and $process.ExitCode -eq 1603 -and (Select-String -Path $log -SimpleMatch 'Another camera registration' -Quiet)) { return }
    if ($process.ExitCode -or $Reject) {
        Select-String -Path $log -Pattern 'Return value 3' -Context 14,2 | Out-String | Write-Host
        throw "MSI $mode failed $($process.ExitCode)"
    }
}
function Test-Camera($present) {
    if ((Test-Path $key) -ne $present -or (Test-Path $frames) -ne $present) { throw "Camera state mismatch expected=$present" }
    if (!$present) { return }
    if ((Get-Item $key).GetValue('') -ne $source -or (Get-Item $key).GetValue('ThreadingModel') -ne 'Both' -or
        (Get-Item $state).GetValue('CameraPath') -ne $source) { throw 'Incorrect COM registration' }
    $acl=Get-Acl $frames
    if (!$acl.AreAccessRulesProtected) { throw 'Frame folder inherited unbounded rights' }
    foreach ($sid in 'S-1-5-18','S-1-5-19','S-1-5-20','S-1-5-4','S-1-5-32-544') {
        if ($sid -notin $acl.GetAccessRules($true,$false,[System.Security.Principal.SecurityIdentifier]).IdentityReference.Value) {throw "Missing $sid"}
    }
}
function Test-Payload {
    if (!(Test-Path $shortcut)) { throw 'Missing shortcut' }
    if ($Fixture) { return }
    $usbPackage="$root\Drivers\USBip-0.9.8.1-x64.exe"
    if ((Get-FileHash $usbPackage).Hash -ne '38cad6d4432b52d5bb9409d9ad03b72fdffc4ada4cd3a48fbeca1a2752a8518a') {throw 'USBip SHA mismatch'}
    if ((Get-AuthenticodeSignature $usbPackage).Status -ne 'Valid') {throw 'USBip signature invalid'}
    Write-Host 'PASS W13 optional USBip installer digest and Authenticode'
    $manager="$root\Dependencies\MicSetup.exe"
    if (!(Test-Path $manager) -or (Test-Path "$root\Dependencies\WaveRT\HoshiLinkMic.sys")) {throw 'Unexpected driver payload'}
    if ((Start-Process $manager -ArgumentList install -PassThru -Wait).ExitCode -ne 2) {throw 'Absent driver should return file not found'}
    if ((Start-Process $manager -ArgumentList remove -PassThru -Wait).ExitCode -ne 0) {throw 'Absent driver remove should be idempotent'}
    Write-Host 'PASS missing driver and idempotent remove'
    foreach ($line in Get-Content work/installer/HoshiLink/Tools/SHA256SUMS -Encoding utf8) {
        $hash,$file = $line -split '  \./',2
        if ((Get-FileHash -LiteralPath (Join-Path $root $file)).Hash -ne $hash) { throw $file }
    }
}
Invoke-Installer i 'ADDLOCAL=Main,VirtualCamera' (Resolve-Path work/previous.msi).Path
Test-Camera $true
Invoke-Installer i
try {
    Test-Camera $true
    Test-Payload
    Write-Host 'PASS MSI upgrade preserved camera'
    $code=(Get-Item $state).GetValue('ProductCode')
    Invoke-Installer i 'REMOVE=VirtualCamera' $code
    Test-Camera $false
    New-Item $key -Force -Value 'foreign.dll' | Out-Null
    Invoke-Installer i 'ADDLOCAL=VirtualCamera' $code -Reject
    if ((Get-Item $key).GetValue('') -ne 'foreign.dll') { throw 'Overwrote foreign camera' }
    Remove-Item $key
    Write-Host 'PASS MSI protected unrelated camera'
    Invoke-Installer i 'ADDLOCAL=VirtualCamera' $code
    Test-Camera $true
    Remove-Item $source
    Remove-ItemProperty $key ThreadingModel
    Invoke-Installer famus
    Test-Camera $true
    Test-Payload
    Write-Host 'PASS MSI on-demand registration, removal, file and registry repair'
    if (!$Fixture) {
        & "$PSScriptRoot/smoke.ps1" -Root $root
        if (Get-Process adb -ErrorAction SilentlyContinue | Where-Object Path -eq "$root\Dependencies\adb.exe") {
            & "$root\Dependencies\adb.exe" kill-server
        }
        & "$PSScriptRoot/mf-check.ps1" -Root $root -Hosted
    }
} finally { Invoke-Installer x }
Test-Camera $false
if ((Test-Path $root) -or (Test-Path $state) -or (Test-Path $shortcut)) { throw 'Incomplete uninstall' }
Invoke-Installer i
try {
    Test-Camera $false
    Test-Payload
    if (!$Fixture) {
        & "$PSScriptRoot/smoke.ps1" -Root $root
        if (Get-Process adb -ErrorAction SilentlyContinue | Where-Object Path -eq "$root\Dependencies\adb.exe") {
            & "$root\Dependencies\adb.exe" kill-server
        }
    }
} finally { Invoke-Installer x }
Test-Camera $false
if ((Test-Path $root) -or (Test-Path $state) -or (Test-Path $shortcut)) { throw 'Incomplete default uninstall' }
Write-Host 'PASS MSI clean uninstall with/without camera, default off'
