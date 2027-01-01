param([string]$Root="$env:ProgramFiles\HoshiLink",[switch]$Hosted,[string]$Report="$PWD\camera-result.json")
$ErrorActionPreference='Stop'
$frames="$env:ProgramData\ScrcpyMF52-Frames"
$key='HKLM:\SOFTWARE\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}\InprocServer32'
function Read-Setting($path,$name) {
    try { (Get-ItemPropertyValue -LiteralPath $path -Name $name -ErrorAction Stop) } catch { 'unset-or-unreadable' }
}
$os=Get-CimInstance Win32_OperatingSystem
$result=[ordered]@{
    system=$os.Caption; build=$os.BuildNumber; session=[Diagnostics.Process]::GetCurrentProcess().SessionId
    interactive=[Environment]::UserInteractive
    elevated=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    registered=(Test-Path $key); frameDirectory=(Test-Path $frames)
    cameraPolicy=Read-Setting 'HKLM:\SOFTWARE\Policies\Microsoft\Camera' AllowCamera
    appPolicy=Read-Setting 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy' LetAppsAccessCamera
    outcome='FAIL'; stage='preflight'; code=''
}
foreach ($scope in 'HKCU','HKLM') {
    $consent=$scope+':\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam'
    $result[$scope]=Read-Setting $consent Value
    $result[$scope+'Desktop']=Read-Setting "$consent\NonPackaged" Value
}
function Get-Services {
    @(Get-Service -Name FrameServer,FrameServerMonitor,CameraFrameServerMonitor,DeviceAssociationService -ErrorAction SilentlyContinue |
        ForEach-Object { "$($_.Name) $($_.StartType) $($_.Status)" })
}
$result.before=Get-Services
$producer=$null
try {
    if (!$result.registered -or !$result.frameDirectory) {throw 'Missing camera registration'}
    $source=(Get-Item $key).GetValue('')
    if ($source -ne "$Root\Dependencies\ScrcpySource.dll" -or !(Test-Path $source)) {throw 'Camera path mismatch'}
    $result.permissions=@((Get-Acl $frames).GetAccessRules($true,$true,[System.Security.Principal.SecurityIdentifier]) | ForEach-Object {
        $sid=$_.IdentityReference.Value
        if ($sid.Length -gt 18) {$sid='account'}
        "$sid $($_.AccessControlType) $($_.FileSystemRights)"
    })
    $result.stage='frame_file'
    $result.access=(& "$Root\Dependencies\Broker.exe" --access | Out-String).Trim()
    if ($LASTEXITCODE) {throw 'Frame write/mapping denied'}
    $result.stage='library'
    if (!(Test-Path "$env:SystemRoot\System32\mfsensorgroup.dll")) { throw 'MF virtual camera library missing' }
    $result.stage='pattern'
    $producer=New-Object Diagnostics.Process
    $producer.StartInfo.FileName="$Root\Dependencies\Pattern.exe"
    $producer.StartInfo.UseShellExecute=$false
    $producer.StartInfo.RedirectStandardInput=$true
    $producer.StartInfo.RedirectStandardOutput=$true
    $producer.StartInfo.WorkingDirectory="$Root\Dependencies"
    $null=$producer.Start()
    if($producer.WaitForExit(3500)){
        $line=$producer.StandardOutput.ReadToEnd()
        if ($line -match 'HLMF ([a-z_]+) ([a-fA-F0-9]{8})') {
            $result.stage=$Matches[1]; $result.code=$Matches[2]
        }
        if ($result.code -eq '80070005') {
            $result.outcome='ACCESS_DENIED'
            if ($Hosted -and $env:RUNNER_ENVIRONMENT -eq 'github-hosted' -and $os.ProductType -ne 1 -and $result.stage -eq 'start') {
                Write-Warning 'Virtual camera Start denied on Windows Server. End-to-end check remains unverified.'
                return
            }
        }
        throw "Camera startup failed $line"
    }
    $result.stage='reader'
    $reader=Start-Process "$Root\Dependencies\Probe.exe" -PassThru -NoNewWindow
    if (!$reader.WaitForExit(30000)) { $reader.Kill(); throw 'Probe timeout' }
    if ($reader.ExitCode) {throw "MF reader failed $($reader.ExitCode)"}
    $result.outcome='PASS'; $result.stage='60-moving-frames'
} finally {
    if ($producer -and $producer.Id -and !$producer.HasExited) {
        $producer.StandardInput.Close()
        if (!$producer.WaitForExit(5000)) { $producer.Kill(); $producer.WaitForExit() }
    }
    $result.after=Get-Services
    $result | ConvertTo-Json -Depth 4 | Tee-Object -FilePath $Report | Write-Host
    if ($Hosted -and $env:GITHUB_STEP_SUMMARY) {
        "Camera: **$($result.outcome)** · $($result.stage) $($result.code) · $($result.system)" >> $env:GITHUB_STEP_SUMMARY
    }
}
