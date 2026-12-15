$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
New-Item -Type Directory -Force tools | Out-Null
Copy-Item chaperone_info.vrchap tools -Force
(Get-Content Profile.cs -Raw).Replace('if(Running("AMS2","AMS2AVX")) throw new Exception("Close AMS2 before changing camera settings.");','if(!file.StartsWith(Path.GetTempPath()) || !file.EndsWith("camera.xml"))throw new Exception("Fixtures only");') | Set-Content tools\ProfileFixture.cs
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /out:tools\Tests.exe /reference:System.Web.Extensions.dll tools\ProfileFixture.cs Tests.cs
if($LASTEXITCODE){throw 'Test compilation failed'}
.\tools\Tests.exe
if($LASTEXITCODE){throw 'Test failure'}
}finally{Pop-Location}
