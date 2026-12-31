$ErrorActionPreference = 'Stop'
$msi = (Get-Item release/*-win-x64.msi).FullName
$root = "$env:LOCALAPPDATA\Programs\HoshiLink"
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'HoshiLink.lnk'
if ((Test-Path $root) -or (Test-Path $shortcut)) { throw 'Test requires a clean runner' }
function Invoke-Installer($mode) {
    $log = "$PWD\work\msi-$mode.log"
    $process = Start-Process msiexec.exe -ArgumentList "/$mode `"$msi`" /qn /norestart /L*v `"$log`"" -Wait -PassThru
    if ($process.ExitCode) {
        Select-String -Path $log -Pattern 'Return value 3' -Context 15,2
        throw "MSI $mode failed $($process.ExitCode)"
    }
}
function Test-Payload {
    foreach ($line in Get-Content work/installer/HoshiLink/Tools/SHA256SUMS -Encoding utf8) {
        $hash,$file = $line -split '  \./',2
        if ((Get-FileHash -LiteralPath (Join-Path $root $file)).Hash -ne $hash) { throw $file }
    }
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    if ($link.TargetPath -ne "$root\HoshiLink.exe") { throw 'Invalid shortcut' }
}
Invoke-Installer i
try {
    Test-Payload
    Remove-Item "$root\Dependencies\HoshiAEC.dll"
    Invoke-Installer fa
    Test-Payload
    & "$PSScriptRoot/smoke.ps1" -Root $root
} finally { Invoke-Installer x }
if ((Test-Path "$root\HoshiLink.exe") -or (Test-Path $shortcut)) { throw 'Incomplete uninstall' }
