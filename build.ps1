# Builds ashikuOS.exe with the C# compiler that ships inside Windows. Nothing to install.
param([string]$Name = 'ashikuOS.exe')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$out = "$root\$Name"
$ico = "$root\src\ashikuOS.ico"
$common = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',"/out:$out","/win32manifest:$root\src\app.manifest",
  "/lib:$fw,$fw\WPF",'/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:PresentationFramework.dll','/r:PresentationCore.dll','/r:WindowsBase.dll','/r:UIAutomationClient.dll','/r:UIAutomationTypes.dll','/r:System.Xaml.dll',
  '/r:System.dll','/r:System.Web.Extensions.dll','/r:System.Core.dll','/r:System.Data.dll','/r:System.Xml.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:Microsoft.CSharp.dll')
$common += Get-ChildItem "$root\src\pay\*.png" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
$src = (Get-ChildItem "$root\src\*.cs").FullName
if (-not (Test-Path $ico)) {
  & "$fw\csc.exe" $common $src
  if ($LASTEXITCODE) { throw 'Build failed' }
  Start-Process $out -ArgumentList '--make-icon',"`"$ico`"" -Wait
}
& "$fw\csc.exe" $common "/win32icon:$ico" $src
if ($LASTEXITCODE) { throw 'Build failed' }
"Built $out"
