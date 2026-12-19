$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 function Write-Package($name,$folder,$items){
    $path=Join-Path (Split-Path $PSScriptRoot -Parent) "$name.zip"
    $stream=[IO.File]::Open($path,[IO.FileMode]::Create)
    try {
      $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
      try{
        foreach($item in $items){
          $file=(Resolve-Path -LiteralPath (Join-Path $folder $item)).Path
          [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file,"$name/$item")|Out-Null
        }
      } finally {$zip.Dispose()}
    } finally {$stream.Dispose()}
    $test=[IO.Compression.ZipFile]::OpenRead($path)
    try{
      if($test.Entries.Count -ne $items.Count){throw 'Incomplete ZIP'}
      foreach($entry in $test.Entries){
        $hash=[Security.Cryptography.SHA256]::Create()
        $reader=$entry.Open()
        try{$actual=[BitConverter]::ToString($hash.ComputeHash($reader)).Replace('-','')}finally{$reader.Dispose();$hash.Dispose()}
        $inputFile=Join-Path $folder $entry.FullName.Substring($name.Length+1)
        if($actual -ne (Get-FileHash $inputFile).Hash){throw "File mismatch: $inputFile"}
      }
    }finally{$test.Dispose()}
    Write-Output "$name.zip checked $($items.Count) files"
    $digest=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    "$digest  $name.zip" | Set-Content -LiteralPath "$path.sha256" -Encoding ascii
    Write-Output "$digest  $name.zip"
 }
 if ((Get-Item '..\dist\AMS2VirtualVR\AMS2VirtualVR.exe').VersionInfo.ProductVersion -ne '1.1-beta.2') {
    throw 'Rebuild the 1.1 beta launcher before packaging.'
 }
 Write-Package 'AMS2VirtualVR-1.1-beta.2' '..\dist\AMS2VirtualVR' @('AMS2VirtualVR.exe','LookInput.dll','README.txt','OpenVR-LICENSE.txt','chaperone_info.vrchap','ams2virtualvr/driver.vrdrivermanifest','ams2virtualvr/bin/win64/driver_ams2virtualvr.dll')
 Write-Package 'AMS2VirtualVR-1.1-beta.2-source' '.' @('BUILD.md','README.md','setup.png','.github/workflows/windows.yml','RELEASE.md','.gitattributes','.gitignore','README.txt','Profile.cs','Look.cs','LookWindow.cs','Input.c','LookPose.h','LookTest.cpp','Window.cs','Tests.cs','build.ps1','Build-UI.ps1','Test.ps1','Package.ps1','Smoke.ps1','driver.vrdrivermanifest','driver.cpp','probe.cpp','chaperone_info.vrchap','sdk/LICENSE','sdk/openvr.h','sdk/openvr_driver.h')
}finally{Pop-Location}
