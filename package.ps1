# Makes the download: dist\ashikuOS-<version>.zip. Personal settings are never included.
$ErrorActionPreference = 'Stop'; $r = $PSScriptRoot
$v = [regex]::Match([IO.File]::ReadAllText("$r\src\App.cs"), 'Version = "([^"]+)"').Groups[1].Value
& "$r\build.ps1" -Name 'dist-build.exe'
$t = "$r\dist\ashikuOS-$v"; if (Test-Path $t) { Remove-Item $t -Recurse -Force }
New-Item -ItemType Directory -Force "$t\data" | Out-Null; Move-Item "$r\dist-build.exe" "$t\ashikuOS.exe" -Force
Copy-Item "$r\install.ps1", "$r\uninstall.ps1", "$r\Install.bat", "$r\Uninstall.bat", "$r\Restore taskbar.bat", "$r\Export icons from my Mac.command", "$r\LICENSE", "$r\README.md" $t
Copy-Item "$r\data\fonts" "$t\data" -Recurse
Compress-Archive "$t" "$r\dist\ashikuOS-$v.zip" -Force
"Packed $r\dist\ashikuOS-$v.zip"
