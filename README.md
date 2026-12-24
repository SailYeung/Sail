# METRO POLICE — Mobile Open-World Police Simulator

A single-player, mobile-first police simulation project targeting Android, with OnePlus 13 as the initial reference device.

## Design decisions
- No work shifts, clock-in, clock-out, or mandatory schedules.
- The player can patrol whenever they want.
- Free-roam city with optional dispatch calls and self-initiated traffic enforcement.
- Third-person camera by default; first-person camera is planned.
- Realistic procedural policing, reports, evidence, and fair-play scoring.
- Single-player only.

## Technology
- Unity 6 (or a compatible recent Unity LTS release)
- Universal Render Pipeline (URP)
- C#
- Android build target
- New Input System recommended for production; the starter controller also exposes simple UI joystick/button hooks.

## Repository structure
- `Assets/Scripts/Player`: third-person mobile movement and camera
- `Assets/Scripts/UI`: touch joystick and action button
- `Assets/Scripts/Vehicles`: police vehicle driving
- `Assets/Scripts/Dispatch`: optional dispatch incidents
- `Docs`: game design and setup notes

## Current status
The repository contains starter C# gameplay modules for mobile third-person movement, touch joystick/look input, camera mode switching, police vehicle driving, dispatch incidents, and a player-led traffic-stop procedure tracker. It is source code, not a compiled APK or a complete Unity project yet. Art, city environment, animation controller, audio, Unity scene assets, and device testing still need to be completed in the Unity Editor.

## First playable milestone
1. Create a Unity 6 URP 3D project.
2. Copy the scripts into the matching `Assets/Scripts` folders.
3. Add a Player object with CharacterController and the mobile controller.
4. Add a Canvas with the mobile joystick and action buttons.
5. Add a vehicle with Rigidbody and colliders.
6. Add a DispatchSystem object to the scene.
7. Build for Android and test on the OnePlus 13.

See [Docs/GAME_DESIGN.md](Docs/GAME_DESIGN.md) and [Docs/ANDROID_SETUP.md](Docs/ANDROID_SETUP.md).
