# Mobile control layout

The character movement control is a **single virtual joystick**, not a four-direction D-pad.

## Screen layout (landscape)
- Bottom-left: one circular movement joystick. Drag in any direction for 360-degree movement; release to stop.
- Right side: camera-look touch area for rotating the third-person camera.
- Bottom-right: contextual action buttons (interact, enter/exit vehicle, sprint, flashlight, radio, etc.). These are individual action buttons, not movement directions.
- First-person mode: retain the same movement joystick and right-side look area.

## Unity setup
1. Create a Canvas using `Screen Space - Overlay` and a Canvas Scaler set to `Scale With Screen Size`.
2. Add a circular joystick background and child handle under the bottom-left safe area.
3. Add `MobileJoystick` to the joystick root. Assign its Background and Handle RectTransforms.
4. Assign this joystick to `ThirdPersonMobileController.movementJoystick`.
5. Keep the joystick within the safe area and leave enough margin for Android edge gestures.
6. Do not add up/down/left/right movement buttons or a four-way D-pad.
7. Test diagonal input, full-circle movement, release-to-stop, and simultaneous camera look.

## Input behaviour
- Joystick input is camera-relative: pushing up moves toward the camera-facing forward direction.
- Diagonal movement is normalized, preventing faster diagonal movement.
- Sprint remains a separate hold button.
- In the Unity Editor, keyboard movement is only a fallback if no joystick reference is assigned; an assigned joystick takes priority.

## Upper-right minimap
- Place a compact minimap in the **top-right safe area**, clear of the Android status/cutout region.
- Use a circular or softly rounded RawImage with a Mask/RectMask2D and a subtle frame. The minimap must not intercept joystick/look input.
- Create a dedicated orthographic camera facing straight down. Assign a RenderTexture to its Target Texture, then assign that camera and the RawImage to MobileMinimapController.
- Assign the player Transform and an arrow-shaped player marker centered over the map. The controller follows the player and supports North-Up (default) or Player-Up orientation.
- Put minimap-visible roads/buildings/terrain on layers included by the minimap camera; exclude player body, HUD, particles and unnecessary effects. Use a dedicated culling mask to avoid rendering the main scene UI.
- Start with a 256 x 256 RenderTexture and profile GPU cost on the target Android device.
- Tune Orthographic Size for the desired coverage (default 75 m half-height). Hide the map with SetMapVisible(false) when a full-screen interaction is open.
- This controller supplies camera tracking and HUD texture hookup; it does not generate a baked 2D map, route navigation, waypoint markers or fog-of-war.

## Minimap waypoint marker
- Add a waypoint marker RectTransform as a child of the minimap RawImage (or its masked content), with centered anchors and pivot.
- Assign it to MobileMinimapController.waypointMarker. The marker is positioned from the target's world position and clamped to the map edge when the destination is outside the visible map area.
- Call SetWaypoint(targetTransform) for a moving callout/mission target, SetWaypointPosition(worldPosition) for a fixed destination, and ClearWaypoint() when the objective is completed or cancelled.
- The marker rotates toward the destination direction. Keep its visual footprint small so it does not obscure road detail.
- This is a destination indicator only; it does not yet calculate a street-following route or turn-by-turn directions.

## Vehicle HUD switching

Add VehicleHudVisibilityController to the HUD root. Assign VehicleInteractionManager, the enter and exit vehicle controls, and optional on-foot/driving control groups. It listens to VehicleOccupancyChanged and switches visibility automatically. Wire the enter/exit UI Buttons to EnterVehicle() and ExitVehicle() respectively; the controller only manages visibility and does not perform the interaction itself.

## One-click graybox builder

The editor script `Assets/Editor/MetroPolicePrototypeSceneBuilder.cs` adds the menu item **METRO POLICE → Build Graybox Prototype Scene**. It creates a simple street blockout, a capsule officer with CharacterController, a third-person camera rig, an EventSystem, and a landscape Canvas containing:
- A single 360-degree movement joystick at bottom-left.
- A right-side camera-look touch region.
- A hold-to-sprint action button at bottom-right.

The builder assigns the serialized references between these components and saves `Assets/Scenes/MetroPolice_Prototype.unity`. It is editor-only and does not run in a player build. The generated scene still needs in-Unity verification; the builder does not create the minimap, vehicle controls, police interaction UI or production art.
