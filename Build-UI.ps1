$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /target:winexe /out:..\dist\AMS2VirtualVR\AMS2VirtualVR.exe /reference:System.Web.Extensions.dll Profile.cs Look.cs LookWindow.cs Window.cs
if ($LASTEXITCODE){throw 'UI build failed'}
