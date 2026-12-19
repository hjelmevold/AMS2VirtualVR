$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
New-Item -ItemType Directory -Force tools | Out-Null

$z=if($env:ZIG_DIR){$env:ZIG_DIR}else{"..\prototype\tools\zig-windows-x86_64-0.13.0"}
if(!(Test-Path "$z\zig.exe")){throw "Set ZIG_DIR to the folder containing Zig 0.13.0"}
$env:ZIG_GLOBAL_CACHE_DIR="$pwd\tools\cache"
# Omit only unused std::string/vector helpers from the pinned release for freestanding MS ABI compilation.
if((Get-FileHash sdk/openvr_driver.h).Hash -ne '58B08C7E8E6836605C2BDB2B02459D43B6FE5D9DB0C8664AE78D697E8D17A17E'){throw 'Check SDK version'}
$lines=Get-Content sdk/openvr_driver.h
foreach($n in (3430..3431+3520..3526+3553..3555+3567..3573+3701..3729+3883..3928)){$lines[$n-1]=''}
$lines | Set-Content tools/driver-lite.h -Encoding ascii
& "$z\zig.exe" cc -nostdlib -target x86_64-windows-msvc -c driver.cpp -o tools/driver.obj -fno-exceptions -fno-rtti -fno-threadsafe-statics -O2 -Wno-unused-command-line-argument -DOPENVR_NO_STL -I "$z\lib\libc\include\any-windows-any"
if ($LASTEXITCODE) {throw 'Compile failed'}
New-Item -ItemType Directory -Force ../dist/AMS2VirtualVR/ams2virtualvr/bin/win64 | Out-Null
& "$z\zig.exe" cc -target x86_64-windows-gnu -O2 -shared Input.c -ldinput8 -ldxguid -o ../dist/AMS2VirtualVR/LookInput.dll -s
if ($LASTEXITCODE) {throw 'DirectInput build failed'}
& "$z\zig.exe" cc -shared tools/driver.obj -o ../dist/AMS2VirtualVR/ams2virtualvr/bin/win64/driver_ams2virtualvr.dll -s
if ($LASTEXITCODE) {throw 'Link failed'}
& "$z\zig.exe" cc -nostdlib -target x86_64-windows-msvc -c probe.cpp -o tools/probe.obj -fno-exceptions -fno-rtti -fno-threadsafe-statics -O2 -Wno-unused-command-line-argument -DOPENVR_NO_STL -I "$z\lib\libc\include\any-windows-any"
if ($LASTEXITCODE) {throw 'Probe compile failed'}
& "$z\zig.exe" cc tools/probe.obj -municode -o tools/probe.exe -s
if ($LASTEXITCODE) {throw 'Probe link failed'}

Copy-Item driver.vrdrivermanifest ..\dist\AMS2VirtualVR\ams2virtualvr -Force
Copy-Item chaperone_info.vrchap,README.txt ..\dist\AMS2VirtualVR -Force
Copy-Item sdk\LICENSE ..\dist\AMS2VirtualVR\OpenVR-LICENSE.txt -Force
.\Build-UI.ps1
}finally{Pop-Location}
