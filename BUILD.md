# AMS2VirtualVR 1.1 Beta 2

Windows x64. See README.txt for user instructions. This is an unsigned build. Use a monitor. Curved and triple-screen modes need hardware testing.

## Build from source

Unzip to a new writable directory. Use PowerShell 7, Windows .NET Framework 4.8 and the portable Windows x64 Zig 0.13.0 compiler. Set ZIG_DIR to the folder containing zig.exe. The scripts use only local inputs. Exit SteamVR before rebuilding. The build writes a sibling dist directory.

    $env:ZIG_DIR='D:\Tools\zig-windows-x86_64-0.13.0'
    .\build.ps1
    .\Test.ps1
    .\Package.ps1

Compiler archive https://ziglang.org/download/0.13.0/zig-windows-x86_64-0.13.0.zip
SHA256 d859994725ef9402381e557c60bb57497215682e355204d754ee3df75ee3c158

The Valve headers in sdk are pinned to https://github.com/ValveSoftware/openvr/tree/v2.18.4 and distributed with their license. To compile the Microsoft C++ ABI without Visual Studio, build.ps1 verifies the driver header and blanks unused STL convenience helpers only in a temporary copy. Review those line ranges before any SDK upgrade. The synthetic camera XML tests compile a fixture-only copy of the camera write guard so the tests can run while racing.

Build before testing. The build compiles LookInput.dll against Windows DirectInput 8. Test.ps1 compiles LookTest.cpp against the driver's LookPose.h and checks the session mapping, yaw signs, angle, centering and stale input without starting SteamVR. The driver reads a single 64-bit sample with a millisecond tick count in bits 8–39 and signed direction in bits 0–7. Samples expire after 150 ms.

## Live checks

Connect a wheel and button box. Test both directions separately, simultaneously and on release. Confirm that disabling the bindings restores the original launcher exit behavior. Check vrserver.txt for "Instant look connected" during a bound session.

Smoke.ps1 -DiagonalInches 24 -DistanceCm 60 -StartVR launches an isolated test session using the packaged driver, then runs the development probe. Exit SteamVR before launching the GUI. The GUI supports --launch to start a saved setup, --launch followed by a quoted installation folder for a one-time selection, and --preview to render its window to preview.png in the current directory. The UI stores display preferences, SteamVR settings, logs and its temporary path registry under LocalAppData\AMS2VirtualVR. It sets environment variables only on the SteamVR child process.

The display component requests square per-eye rendering and identical eye transforms. The virtual display uses a monotonic performance counter for scanout timing. It discards the stereo compositor output. The AMS2 companion window is the actual user display. This revision replaces the old windowed preview that coincided with SteamVR's -202 alert.

## Verification limits

The historical measurement was 46.611 by 30.138 degrees on the calibrated 24-inch 16:10 setup at 60 cm. Version 1.0 uses the same tangents. The change to virtual scanout still needs visual verification on track. SteamVR 2.19.7 reached Ready in both tests. On the local GPU the compositor logged 16 Failed to create SRV messages at motion encoder initialization. Frame submissions and presentations advanced during testing. Confirm smoothness, geometry, horizon lock and a clean exit before broad distribution. Verify new SteamVR versions since startup detection depends on runtime log wording. No fresh-machine installation or multi-GPU testing has been performed.


## Windows package and release checks

Package.ps1 writes the Windows ZIP and a source ZIP to the parent directory. It checks each archived file against its input and creates a matching .zip.sha256 file for each archive. The hash belongs to that exact ZIP. Archive timestamps and compiler output can change between builds.

The [workflow](.github/workflows/windows.yml) runs on pushes to main, pull requests and manual runs. It checks the compiler download against the hash above, builds the app and driver, runs Test.ps1 and uploads the package, checksum and release notes as the windows-x64 artifact. Live SteamVR tests are separate.

Only a push of the v1.1-beta.2 tag starts the draft job after a successful build. It checks the downloaded artifact again and attaches the Windows ZIP and checksum to a draft pre-release. The release notes include that build's SHA-256. Review the draft, test its extracted ZIP on Windows and publish manually when ready. GitHub supplies the source archives. The README download links require the published tag and the exact asset names.
