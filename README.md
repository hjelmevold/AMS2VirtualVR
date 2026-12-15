# AMS2VirtualVR

Cockpit horizon lock for **Automobilista 2** on a single flat monitor. The launcher starts SteamVR with a stationary virtual headset so you can drive in the game's normal desktop mirror window without a physical headset.

**Version 1.0 RC2** is an unofficial Windows x64 release candidate. This repository contains the source, including a C# launcher, a C++ OpenVR driver and a diagnostic probe.

## Get started

1. Install Automobilista 2 and SteamVR through Steam. Keep Steam open and exit SteamVR.
2. Follow the [build instructions](BUILD.md) to create the portable app. GitHub's **Download ZIP** contains source files. The build produces the Windows executable and driver together.
3. Open AMS2VirtualVR.exe from the built app folder. Enter your display diagonal in inches and your eye-to-screen distance in centimeters. Check the detected monitor and game folder.
4. Choose **Launch AMS2**, select Steam VR mode if prompted, and drive in cockpit view. Exit AMS2 and SteamVR after the session.

See the [user guide](README.txt) for camera settings, troubleshooting and removal. The optional **Apply preset** button backs up the selected game's VR camera profile before changing seven movement settings. **Restore** reverses those changes. The virtual room is intended for seated monitor use only.

## How it works

The launcher calculates the field of view from the screen dimensions and viewing distance. Both eyes use the same fixed transform and a square projection. The desktop mirror crops the image to the monitor aspect ratio. Changing the rendering resolution adjusts pixel density independently of the viewing angle.

On a 24-inch 16:10 monitor viewed from 60 cm, a controlled rotation test measured 46.611 degrees horizontally and 30.138 degrees vertically. Curved displays and triple-screen setups have not been verified.

## Files and dependencies

- [Window.cs](Window.cs) and [Profile.cs](Profile.cs) implement the interface, Steam library discovery and separate session profile.
- [driver.cpp](driver.cpp) implements the stationary virtual headset and display timing.
- [Tests.cs](Tests.cs) and [probe.cpp](probe.cpp) cover configuration tests and live OpenVR diagnostics.
- [Valve's OpenVR SDK headers](sdk/) are distributed under their [upstream license](sdk/LICENSE).

SteamVR settings and logs stay under `%LOCALAPPDATA%\AMS2VirtualVR`. Review logs for personal information before sharing them.
