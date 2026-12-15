# AMS2VirtualVR 1.0 RC 2

Windows x64. See README.txt for user instructions. This is an unsigned release candidate. Use a single flat panel, not a physical headset.

## Build from source

Unzip to a new writable directory. Use PowerShell 7, Windows .NET Framework 4.8 and the portable Windows x64 Zig 0.13.0 compiler. Set ZIG_DIR to the folder containing zig.exe. The scripts use only local inputs. Exit SteamVR before rebuilding. The build writes a sibling dist directory.

    $env:ZIG_DIR='D:\Tools\zig-windows-x86_64-0.13.0'
    .\build.ps1
    .\Test.ps1
    .\Package.ps1

Compiler archive https://ziglang.org/download/0.13.0/zig-windows-x86_64-0.13.0.zip
SHA256 d859994725ef9402381e557c60bb57497215682e355204d754ee3df75ee3c158

The Valve headers in sdk are pinned to https://github.com/ValveSoftware/openvr/tree/v2.18.4 and distributed with their license. To compile the Microsoft C++ ABI without Visual Studio, build.ps1 verifies the driver header and blanks unused STL convenience helpers only in a temporary copy. Review those line ranges before any SDK upgrade. The synthetic camera XML tests compile a fixture-only copy of the camera write guard so the tests can run while racing.

## Live checks

Smoke.ps1 -DiagonalInches 24 -DistanceCm 60 -StartVR launches an isolated test session using the packaged driver, then runs the development probe. Exit SteamVR before launching the GUI. The GUI supports --launch to start a saved setup, --launch followed by a quoted installation folder for a one-time selection, and --preview to render its window to preview.png in the current directory. The UI stores display preferences, SteamVR settings, logs and its temporary path registry under LocalAppData\AMS2VirtualVR. It sets environment variables only on the SteamVR child process.

The display component requests square per-eye rendering and identical eye transforms. The virtual display uses a monotonic performance counter for scanout timing. It discards the stereo compositor output. The AMS2 companion window is the actual user display. This revision replaces the old windowed preview that coincided with SteamVR's -202 alert.

## Verification limits

The historical measurement was 46.611 by 30.138 degrees on the calibrated 24-inch 16:10 setup at 60 cm. The RC uses the same tangents. The change to virtual scanout still needs visual verification on track. SteamVR 2.19.7 reached Ready in both tests. On the local GPU the compositor logged 16 Failed to create SRV messages at motion encoder initialization. Frame submissions and presentations advanced during testing. Confirm smoothness, geometry, horizon lock and a clean exit before broad distribution. Verify new SteamVR versions since startup detection depends on runtime log wording. No fresh-machine installation or multi-GPU testing has been performed.

