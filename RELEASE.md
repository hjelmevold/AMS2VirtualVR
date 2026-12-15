Drive Automobilista 2 in cockpit view with horizon lock on one flat monitor. The launcher calculates the field of view from your screen size and seating distance. No headset is required.

### Install on Windows x64

1. Install AMS2 and SteamVR through Steam. Keep Steam open and exit SteamVR.
2. Under **Assets**, download **AMS2VirtualVR-1.0.zip**. The source archives are for developers.
3. Check the ZIP against the SHA-256 below with `Get-FileHash .\AMS2VirtualVR-1.0.zip -Algorithm SHA256` in PowerShell. Stop if the hashes differ. The launcher is unsigned and Windows may show a warning.
4. Choose **Extract All** and open **AMS2VirtualVR.exe** in the extracted folder. Keep the driver subfolder alongside it.
5. Enter the screen diagonal in inches and eye distance in centimeters. Check the display and game folder, then choose **Launch AMS2**. Select Steam VR mode if prompted.

**Apply preset** backs up and changes seven VR camera settings, including for physical headset sessions. To undo this, exit AMS2 and SteamVR, reopen the launcher, select the same installation and choose **Restore**.

For removal, close the launcher after restoring any camera changes, then delete its extracted folder. See the bundled **README.txt** for optional settings cleanup, troubleshooting and limitations. Curved and triple-screen setups are unverified.
