# AMS2VirtualVR 1.1 Beta 2

Cockpit horizon lock for **Automobilista 2** on a monitor. The launcher starts SteamVR with a virtual headset with a fixed position so you can drive in the game's normal desktop mirror window without a physical headset.

**[Download AMS2VirtualVR 1.1-beta.2 for Windows x64](https://github.com/hjelmevold/AMS2VirtualVR/releases/download/v1.1-beta.2/AMS2VirtualVR-1.1-beta.2.zip)** · [SHA-256](https://github.com/hjelmevold/AMS2VirtualVR/releases/download/v1.1-beta.2/AMS2VirtualVR-1.1-beta.2.zip.sha256) · [Releases](https://github.com/hjelmevold/AMS2VirtualVR/releases)

The beta links go live when the pre-release is published. [Stable 1.0](https://github.com/hjelmevold/AMS2VirtualVR/releases/tag/v1.0) remains available. GitHub's green **Code → Download ZIP** button provides the [source for building the app](BUILD.md).

## First drive

1. Install Automobilista 2 and SteamVR through Steam. Leave Steam open and SteamVR closed.
2. [Verify the download](#verify-the-download), then right-click **AMS2VirtualVR-1.1-beta.2.zip** and choose **Extract All**. Keep the entire folder together.
3. Open **AMS2VirtualVR.exe**. For a single display, enter your monitor diagonal in inches and the distance from your eyes to the screen in centimeters. Check the resolution, refresh rate and game folder.
4. Check **VR camera**. The optional **Apply preset** backs up seven movement settings and changes them for all VR sessions, including physical headsets. If no camera profile exists, start AMS2 in Steam VR mode once through the launcher, reach the main menu, then exit AMS2 and SteamVR before applying the preset.
5. Choose **Launch AMS2**. Select Steam VR mode if prompted and drive in cockpit view. Exit AMS2 and SteamVR after driving.

![Triple mode preview for a 5760 × 1080 mirror with a 47 cm center panel viewed from 90 cm](setup.png)

## Instant look left / right

Open **Instant look…** and choose **Bind left** or **Bind right**. Press a wheel or button-box button for each direction. The two buttons may be on different DirectInput controllers. Set **Angle per side** (1° to 180°, default 45°), choose **Done**, then **Save settings** or **Launch AMS2**. **Clear bindings** removes both assignments and keeps your angle.

Hold a button to turn the virtual headset without a pan. Release it to center. Holding both also centers the view. Remove duplicate look assignments in AMS2 so the game's camera movement won't combine with instant look. With bindings enabled, the launcher stays hidden while you drive and closes when AMS2 or SteamVR exits.

## Experimental displays

- **Auto** reads `triplescreensettings.xml` from Documents under `Automobilista 2` or `Automobilista 2 Beta` according to the selected game. Either enabled flag activates a valid layout. Disabled, missing or invalid settings fall back to single flat. **Triple** lets you test a valid file with both flags off.
- **Triples** require three matching landscape resolutions. Span the AMS2 mirror across all three. The launcher uses the center panel width and eye distance to preserve center scale across one flat projection. It cannot render independent side views or correct for angles, offsets or bezels.
- **Curved** estimates the angle between the screen edges from the panel radius in millimeters and distance to the center. Try **Single flat** for center scale or **Curved** for edge coverage. Neither mode warps the image.

These modes need hardware testing. Please include screen measurements, resolution, radius or side angles, preview FOV and any stretching or horizon issues in reports. See the [user guide](README.txt).

## Verify the download

In PowerShell, open the folder containing the downloaded ZIP and run

~~~powershell
Get-FileHash .\AMS2VirtualVR-1.1-beta.2.zip -Algorithm SHA256
~~~

Compare all 64 characters with the hash in the [v1.1-beta.2 release notes](https://github.com/hjelmevold/AMS2VirtualVR/releases/tag/v1.1-beta.2). Letter case does not matter. If they differ, stop and discard the ZIP. This unofficial build is unsigned. A matching checksum confirms file integrity and does not establish publisher identity. Windows may display a warning.

Inspect the [Windows build workflow](.github/workflows/windows.yml) and its [run history](https://github.com/hjelmevold/AMS2VirtualVR/actions/workflows/windows.yml) to see how the package is built and checked.

## Removal

Exit AMS2 and SteamVR. If you used **Apply preset**, open the launcher, select the same game folder and choose **Restore** to recover the original camera settings. Close the launcher and delete the extracted folder. To erase preferences and logs, also delete `%LOCALAPPDATA%\AMS2VirtualVR`. Camera backups remain beside the game's VR profile. See the [user guide](README.txt) for details.

## How it works

The launcher calculates the field of view from the screen dimensions and viewing distance. Both eyes use the same fixed transform and a square projection. The desktop mirror crops the image to the monitor aspect ratio. Changing the rendering resolution adjusts pixel density independently of the viewing angle.

On a 24-inch 16:10 monitor viewed from 60 cm, a controlled rotation test measured 46.611 degrees horizontally and 30.138 degrees vertically. Curved displays and triple-screen setups have not been verified.

## Files and dependencies

- [Window.cs](Window.cs) and [Profile.cs](Profile.cs) implement the interface, Steam library discovery and separate session profile.
- [LookWindow.cs](LookWindow.cs), [Look.cs](Look.cs) and [Input.c](Input.c) handle DirectInput bindings and polling. [LookPose.h](LookPose.h) applies the requested yaw.
- [driver.cpp](driver.cpp) implements the virtual headset and display timing.
- [Tests.cs](Tests.cs) and [probe.cpp](probe.cpp) cover configuration tests and live OpenVR diagnostics.
- [Valve's OpenVR SDK headers](sdk/) are distributed under their [upstream license](sdk/LICENSE).

SteamVR settings and logs stay under `%LOCALAPPDATA%\AMS2VirtualVR`. Review logs for personal information before sharing them.
