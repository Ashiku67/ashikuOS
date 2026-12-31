# Makes the downloads: dist\ashikuOS-Setup.exe and dist\ashikuOS-<version>.zip. Personal settings are never included.
$ErrorActionPreference = 'Stop'; $r = $PSScriptRoot
$v = [regex]::Match([IO.File]::ReadAllText("$r\src\App.cs"), 'Version = "([^"]+)"').Groups[1].Value
& "$r\build.ps1" -Name 'dist-build.exe'
$t = "$r\dist\ashikuOS-$v"; if (Test-Path $t) { Remove-Item $t -Recurse -Force }
New-Item -ItemType Directory -Force "$t\data" | Out-Null; Move-Item "$r\dist-build.exe" "$t\ashikuOS.exe" -Force
Copy-Item "$r\Restore taskbar.bat", "$r\Export icons from my Mac.command", "$r\LICENSE", "$r\README.md" $t
Copy-Item "$r\data\fonts" "$t\data" -Recurse
Compress-Archive "$t" "$r\dist\ashikuOS-$v.zip" -Force
# The installer carries every one of those files inside itself.
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $info = "$r\dist\version.cs"; $full = (@($v.Split('.')) + 0, 0, 0)[0..3] -join '.'
"[assembly: System.Reflection.AssemblyVersion(""$full"")] [assembly: System.Reflection.AssemblyFileVersion(""$full"")]" | Set-Content $info -Encoding utf8
$pack = Get-ChildItem $t -Recurse -File | ForEach-Object { "/resource:$($_.FullName),app/$($_.FullName.Substring($t.Length + 1).Replace('\', '/'))" }
& "$fw\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$r\dist\ashikuOS-Setup.exe" "/win32icon:$r\src\ashikuOS.ico" "/win32manifest:$r\src\app.manifest" "/lib:$fw,$fw\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.dll /r:System.Core.dll /r:Microsoft.CSharp.dll $pack "$r\setup\Setup.cs" $info
if ($LASTEXITCODE) { throw 'Setup build failed' }; Remove-Item $info
"Packed $r\dist\ashikuOS-Setup.exe and ashikuOS-$v.zip"
