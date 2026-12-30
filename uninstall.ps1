# Quits ashikuOS, brings the Windows taskbar back and removes the program and its shortcuts.
param([string]$At = $PSScriptRoot)
if (-not (Test-Path "$At\ashikuOS.exe") -or (Test-Path "$At\src")) { 'Nothing to remove here.'; return }
Start-Process "$At\ashikuOS.exe" -ArgumentList '--quit' -Wait; Start-Sleep 3
Start-Process "$At\ashikuOS.exe" -ArgumentList '--restore' -Wait
foreach ($d in 'Programs', 'Desktop', 'Startup') {
  $f = Join-Path ([Environment]::GetFolderPath($d)) 'ashikuOS.lnk'
  if (Test-Path $f) { $t = (New-Object -ComObject WScript.Shell).CreateShortcut($f).TargetPath; if ($t -eq "$At\ashikuOS.exe") { Remove-Item $f } }
}
Set-Location $env:TEMP
foreach ($n in 'ashikuOS.exe', 'data', 'Restore taskbar.bat', 'LICENSE', 'README.md', 'Uninstall.bat', 'uninstall.ps1') { Remove-Item (Join-Path $At $n) -Recurse -Force -ErrorAction SilentlyContinue }
if (-not (Get-ChildItem $At -Force)) { Remove-Item $At }
'ashikuOS has been removed.'
