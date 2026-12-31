$ErrorActionPreference='Stop'
$env:HOSHILINK_UI_TEST='1'
$env:HOSHILINK_LAYOUT_TEST='1'
foreach ($code in (Get-ChildItem apps/i18n/*.json).BaseName) {
    $env:HOSHILINK_TEST_LANG=$code
    & "$PSScriptRoot/smoke.ps1"
}
