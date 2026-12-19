Drive Automobilista 2 in cockpit view with horizon lock on a monitor. The launcher calculates the field of view from your screen size and seating distance. No headset is required.

### Changelog for 1.1 Beta 2

- **Instant look left / right.** Bind DirectInput wheel or button-box buttons in **Instant look…**. Hold a button to turn immediately and release to center. Set the angle per side from 1° to 180° (default 45°). **Clear bindings** removes both assignments. Choose **Done**, then save or launch. Remove duplicate look bindings in AMS2.

### Returning features from Beta 1

- **Experimental support for curved monitors and ultrawides.** Select Curved and enter the radius in millimeters to estimate the field of view from edge to edge.
- **Experimental support for triple-screen setups.** Auto reads `triplescreensettings.xml` from the selected game's Documents folder (`Automobilista 2` or `Automobilista 2 Beta`). Span the AMS2 mirror across three matching landscape panels. Select Triple to test a valid layout with the game's triple-screen flags disabled.
- **Single flat** skips triple-screen detection and keeps the original field-of-view calculation.

### Testing and known limitations

Manual testing in AMS2 with a **Fanatec ClubSport Wheel Base V2.5 (CSW 2.5)** confirmed that assigning and clearing buttons, changing the look angle, and looking left and right instantly all worked as expected.

Curved and triple-screen setups still need testing on real hardware.

Both experimental modes use one flat mirror image. Expect edge distortion on angled or curved screens. Please report your display geometry, FOV, mirror size and horizon behavior on real hardware.

### Install on Windows x64

1. Install AMS2 and SteamVR through Steam. Keep Steam open and exit SteamVR.
2. Under **Assets**, download **AMS2VirtualVR-1.1-beta.2.zip**. The source archives are for developers.
3. Check the ZIP against the SHA-256 below with `Get-FileHash .\AMS2VirtualVR-1.1-beta.2.zip -Algorithm SHA256` in PowerShell. Stop if the hashes differ. The launcher is unsigned and Windows may show a warning.
4. Choose **Extract All** and open **AMS2VirtualVR.exe** in the extracted folder. Keep the driver subfolder alongside it.
5. For a single display, enter the screen diagonal in inches and eye distance in centimeters. Check the display and game folder, then choose **Launch AMS2**. Select Steam VR mode if prompted.

**Apply preset** backs up and changes seven VR camera settings, including for physical headset sessions. To undo this, exit AMS2 and SteamVR, reopen the launcher, select the same installation and choose **Restore**.

For removal, close the launcher after restoring any camera changes, then delete its extracted folder. See the bundled **README.txt** for optional settings cleanup, troubleshooting and limitations.
