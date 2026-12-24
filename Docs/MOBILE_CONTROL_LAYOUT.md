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
