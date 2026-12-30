# Copies ashikuOS into your user folder and adds shortcuts. No administrator rights needed.
param([string]$To = "$env:LOCALAPPDATA\Programs\ashikuOS", [switch]$NoShortcuts, [switch]$NoStart)
$ErrorActionPreference = 'Stop'
$from = $PSScriptRoot
if (-not (Test-Path "$from\ashikuOS.exe")) { & "$from\build.ps1" }
$old = "$To\ashikuOS.exe"
if (Test-Path $old) { Start-Process $old -ArgumentList '--quit' -Wait; Start-Sleep 3 }
New-Item -ItemType Directory -Force "$To\data" | Out-Null
Copy-Item "$from\ashikuOS.exe", "$from\uninstall.ps1", "$from\Uninstall.bat", "$from\Restore taskbar.bat", "$from\LICENSE", "$from\README.md" $To -Force
Copy-Item "$from\data\fonts" "$To\data" -Recurse -Force
Get-ChildItem $To -Recurse -File | Unblock-File
if (-not $NoShortcuts) {
  $sh = New-Object -ComObject WScript.Shell
  foreach ($d in [Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop')) {
    $l = $sh.CreateShortcut("$d\ashikuOS.lnk"); $l.TargetPath = $old; $l.WorkingDirectory = $To; $l.Save()
  }
}
"ashikuOS is installed in $To"
if (-not $NoStart) { Start-Process $old }
