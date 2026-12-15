AMS2VirtualVR    1.0    |    Windows x64
=============================================

Use AMS2's SteamVR cockpit view on a single flat monitor. This is an
unofficial, unsigned build. No headset is needed. The
virtual seated room is for monitor use only.

Installation and verification
-----------------------------
Use Windows x64 with .NET Framework 4.8. Download AMS2VirtualVR-1.0.zip
from https://github.com/hjelmevold/AMS2VirtualVR/releases/tag/v1.0
Open PowerShell in the download folder and run

    Get-FileHash .\AMS2VirtualVR-1.0.zip -Algorithm SHA256

Compare the hash with the release notes. Stop if they differ. This checks
file integrity. The app is unsigned and Windows may show a warning.
Right-click the ZIP and choose Extract All. Keep the driver subfolder
beside the executable. Running the EXE from inside the ZIP will fail.

First drive
-----------
1. Install Automobilista 2 and SteamVR via Steam. Extract this
   entire ZIP to a local folder. Leave Steam open and SteamVR closed.
2. Run AMS2VirtualVR.exe. Enter the active panel diagonal in inches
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

Display settings
----------------
The two FOV angles are calculated from screen geometry. Pixel density
and refresh rate affect performance without changing the target angles.
The virtual render target is square per eye. The defaults are based on
the primary display on first run. Refresh and render values are saved.
If performance drops, reduce Pixels per side. A tested starting point
for a 1920 x 1200 screen is 1920 pixels per side at 60 Hz. The launcher
targets one flat screen. Curved and triple-screen setups are unverified.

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
