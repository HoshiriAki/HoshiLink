# SPDX-License-Identifier: Apache-2.0
# Collect metadata only. A per-run Summary.zip is already created without PowerShell.
param([Parameter(Mandatory=$true)][datetime]$Since)
$ErrorActionPreference = 'Stop'
$results = Join-Path $PSScriptRoot 'Results'
$items = @(Get-ChildItem -LiteralPath $results -Directory | Where-Object { $_.CreationTime -ge $Since } | Sort-Object Name)
if (!$items.Count) { throw 'No matching results' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$file = Join-Path $results ('Reports-' + [guid]::NewGuid().ToString('N') + '.zip')
$zip = [System.IO.Compression.ZipFile]::Open($file,'Create')
try {
  foreach ($item in $items) {
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {continue}
    foreach ($entry in (Get-ChildItem -LiteralPath $item.FullName -File)) {
      if ($entry.Extension -notin @('.json','.csv') -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) {continue}
      [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$entry.FullName,($item.Name+'/'+$entry.Name))
    }
  }
} finally {$zip.Dispose()}
Write-Output $file
