param(
    [Parameter(Mandatory=$true)][ValidateRange(5,200)][double]$DiagonalInches,
    [Parameter(Mandatory=$true)][ValidateRange(10,500)][double]$DistanceCm,
    [ValidateRange(1,20000)][int]$Width=1920,
    [ValidateRange(1,20000)][int]$Height=1200,
    [string]$Runtime='C:\Program Files (x86)\Steam\steamapps\common\SteamVR',
    [switch]$SquareCrop=$true,
    [switch]$StartVR,
    [switch]$LaunchGame
)
$ErrorActionPreference='Stop'
$side=$DiagonalInches*2.54/[math]::Sqrt($Width*$Width+$Height*$Height)
$x=$side*$Width/(2*$DistanceCm)
$y=$side*$Height/(2*$DistanceCm)
'Target monitor field of view {0:F3} x {1:F3} degrees' -f (360*[math]::Atan($x)/[math]::PI),(360*[math]::Atan($y)/[math]::PI)
# A square eye image needs equal focal lengths in pixels. AMS2 appears
# to fill the monitor with a centered crop, retaining the longer axis.
if($SquareCrop){
    $x=$y=[math]::Max($x,$y)
    'Square eye projection {0:F3} x {0:F3} degrees before mirror crop' -f (360*[math]::Atan($x)/[math]::PI)
}
if($x -le 0.04 -or $y -le 0.04 -or $x -ge 6 -or $y -ge 6){throw 'Geometry outside prototype limits'}
'Expected eye projection L R T B = {0:F6} {1:F6} {2:F6} {3:F6}' -f (-$x),$x,(-$y),$y
if(!$StartVR -and !$LaunchGame){return}
if(Get-Process vrserver,vrmonitor,vrstartup,vrcompositor,AMS2,AMS2AVX -ErrorAction SilentlyContinue){throw 'Exit SteamVR and AMS2 first.'}
if(!(Get-Process steam -ErrorAction SilentlyContinue)){throw 'Sign in to Steam first.'}
$driver=Join-Path $PSScriptRoot '..\dist\AMS2VirtualVR\ams2virtualvr'
if(!(Test-Path "$driver\bin\win64\driver_ams2virtualvr.dll")){throw 'Build the prototype first.'}
$root=Join-Path $PSScriptRoot 'session'
$config="$root\config"
$logs="$root\logs"
New-Item -ItemType Directory -Force $config,$logs | Out-Null
Copy-Item "$PSScriptRoot\chaperone_info.vrchap" "$config\chaperone_info.vrchap" -Force
$paths=@{runtime=@($Runtime);config=@($config);log=@($logs);external_drivers=@($driver);jsonid='vrpathreg';version=1}
$settings=@{
    steamvr=@{forcedDriver='ams2virtualvr';requireHmd=$false;activateMultipleDrivers=$false;pauseCompositorOnStandby=$false;supersampleManualOverride=$true;supersampleScale=1.0;motionSmoothing=$false;enableHomeApp=$false}
    driver_ams2virtualvr=@{enable=$true;tanHalfX=$x;tanHalfY=$y}
}
[IO.File]::WriteAllText("$root\paths.vrpath",($paths|ConvertTo-Json -Depth 4))
[IO.File]::WriteAllText("$config\steamvr.vrsettings",($settings|ConvertTo-Json -Depth 4))
$old=@($env:VR_PATHREG_OVERRIDE,$env:VR_CONFIG_PATH,$env:VR_LOG_PATH)
try {
    $env:VR_PATHREG_OVERRIDE="$root\paths.vrpath"
    $env:VR_CONFIG_PATH=$config
    $env:VR_LOG_PATH=$logs
    $since=Get-Date
    Start-Process "$Runtime\bin\win64\vrstartup.exe" -WindowStyle Hidden
    Start-Sleep 9
    $log=Get-Item "$logs\vrserver.txt"
    if($log.LastWriteTime -lt $since -or !(Select-String -LiteralPath $log.FullName -Pattern 'AMS2VirtualVR fixed pose active' -Quiet)){
        throw "Driver not confirmed. Check $log"
    }
    & "$PSScriptRoot\tools\probe.exe" "$Runtime\bin\win64\openvr_api.dll"
    if($LASTEXITCODE){throw "OpenVR probe failed ($LASTEXITCODE)"}
    if($LaunchGame){
        Write-Host 'Close Room Setup if it appears.'
        while(Get-Process steamvr_room_setup -ErrorAction SilentlyContinue){Start-Sleep 1}
        Start-Process 'steam://launch/1066890/vr'
    }
} finally {
    $env:VR_PATHREG_OVERRIDE,$env:VR_CONFIG_PATH,$env:VR_LOG_PATH=$old
}

