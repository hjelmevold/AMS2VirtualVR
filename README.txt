AMS2VirtualVR    1.1-beta.2    |    Windows x64
=============================================

Use AMS2's SteamVR cockpit view on a monitor. This is an
unofficial, unsigned build. No headset is needed. The
virtual seated room is for monitor use only.

Installation and verification
-----------------------------
Use Windows x64 with .NET Framework 4.8. Download AMS2VirtualVR-1.1-beta.2.zip
from https://github.com/hjelmevold/AMS2VirtualVR/releases/tag/v1.1-beta.2
Open PowerShell in the download folder and run

    Get-FileHash .\AMS2VirtualVR-1.1-beta.2.zip -Algorithm SHA256

Compare the hash with the release notes. Stop if they differ. This checks
file integrity. The app is unsigned and Windows may show a warning.
Right-click the ZIP and choose Extract All. Keep the driver subfolder
beside the executable. Running the EXE from inside the ZIP will fail.

First drive
-----------
1. Install Automobilista 2 and SteamVR via Steam. Extract this
   entire ZIP to a local folder. Leave Steam open and SteamVR closed.
2. Run AMS2VirtualVR.exe. For a single panel enter the diagonal in inches
   and the distance in cm from your eyes to the screen center. Sit
   centered, looking straight at the screen. Use the full game window.
3. Verify the primary display resolution. For a different screen, check
   Override display resolution and enter that screen's pixel dimensions.
   Use the same aspect ratio in the AMS2 VR mirror. This does not change
   Windows display settings or the game's mirror resolution.
4. The AMS2 installation folder is detected from Steam. To change it,
   use Browse or paste the folder containing AMS2AVX.exe. Choose Save
   settings or launch to remember it. Default restores automatic
   selection. Camera settings and backups follow the selected game.
5. Check VR camera. If needed, Apply preset offers to back up and change
   seven AMS2 movement values. This affects physical headset sessions too.
   If the camera file is missing, launch once, reach the main menu,
   exit AMS2 and SteamVR and reopen this launcher.
6. Click Launch AMS2. Choose Steam VR mode if prompted. Use the normal
   AMS2 window and cockpit view. Exit AMS2 and SteamVR after driving.
   Use the launcher again for the next monitor session.

Instant look left / right
-------------------------
1. Connect your wheel or button box before launching. Open Instant look.
2. Choose Bind left and press a DirectInput button. Repeat for Bind right.
   You can use separate controllers. Only buttons 1 to 128 are supported.
3. Set the angle per side (1 to 180 degrees, default 45). Choose Done,
   then Save settings or Launch AMS2. To disable, use Clear bindings,
   Done and Save settings. This keeps your angle.
4. Remove any duplicate in-game look assignments. Hold a button for an
   immediate turn. Release or hold both to center. Avoid recentering
   SteamVR or AMS2 while holding a look button.

Keep LookInput.dll beside the launcher. With bindings set, the launcher
runs hidden until AMS2 or SteamVR exits. If a controller disconnects,
reconnect it and restart the session. Rebind if its device ID changes.
The feature requires a DirectInput game controller. Keyboard-emulating
button boxes need a joystick mode.

Display settings
----------------
The two FOV angles are calculated from screen geometry. Pixel density
and refresh rate affect performance without changing the target angles.
The virtual render target is square per eye. The defaults are based on
the primary display on first run. Refresh and render values are saved.
If performance drops, reduce Pixels per side. A tested starting point
for a 1920 x 1200 screen is 1920 pixels per side at 60 Hz.

Experimental displays (1.1 Beta 2)
----------------------------------
Auto checks triplescreensettings.xml in Documents\Automobilista 2
or Documents\Automobilista 2 Beta for the selected Steam installation.
It checks on selection and again before saving or launching. It uses
triples when AllowTripleScreen or ForceTripleScreen is true and the
geometry is valid. Otherwise it shows the reason and uses single flat.
Triple mode ignores both flags and requires valid geometry. Single flat
and Curved ignore the XML. The launcher never edits this file.

For triples, use three matching landscape resolutions and a centered
seat. Span the AMS2 mirror across all three at the indicated aspect
ratio. The launcher does not resize the window. One flat view uses the
center panel width and eye distance to preserve center scale. The FOV
is for that view. Side angles, offsets and bezels are not corrected.
Expect stretching toward the edges, especially on angled panels.

For a curved ultrawide, try Single flat first to preserve center scale.
Curved mode estimates the horizontal FOV to the panel edges. Enter the
radius in mm (e.g. 1000 for 1000R) and measure to the screen center.
It treats the width from diagonal and aspect as arc length. The wider
view can change center scale. It cannot warp the image to the curve.

Both modes need real hardware testing. Please report the AMS2 edition,
panel resolutions, dimensions, distance, angles or radius, preview FOV,
actual mirror size, edge distortion and horizon behavior.

Troubleshooting
---------------------------
If startup fails, close AMS2 and SteamVR completely. Check Steam prompts,
remove conflicting -novr and -vrnomirror options, and verify SteamVR
files. Open logs shows the private session logs. Review personal paths
before sharing logs. SteamVR updates may change driver compatibility.
The launcher uses the installed Windows .NET Framework 4.8 and the Steam
library configuration. Keep the DLL and manifest in their supplied folders.

The driver loads only for this virtual SteamVR session. Launch SteamVR
normally for a real headset. No permanent driver registration is needed.
The optional camera backup is in the selected game's Documents folder beside
openvrsettings.xml, named openvrsettings.xml.ams2virtualvr.bak. Restore
returns the seven values to their original state and retains a dated copy.

Removal
-------
1. Exit AMS2 and SteamVR. If you applied the preset and want to undo it,
   open the launcher, select the same game installation, click Restore
   and confirm. Repeat for each installation you changed.
2. Close the launcher. Delete its extracted folder and any shortcuts.
3. To remove saved settings and logs, open %LOCALAPPDATA% in Explorer
   and delete only the AMS2VirtualVR folder. This step is optional.
4. Camera backups remain beside openvrsettings.xml. Keep them if you
   may need them later. Leave openvrsettings.xml itself in place.

SteamVR and AMS2 remain installed. No driver unregistration is needed.
