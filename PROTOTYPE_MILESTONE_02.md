# Prototype Milestone 02 — Police vehicle entry and exit

Added `Assets/Scripts/VehicleInteractionManager.cs` and camera target switching in the player camera rig.

## Scene setup
1. Assign player root, CharacterController, ThirdPersonMobileController, and visible player renderers.
2. Assign patrol car PoliceVehicleController and Rigidbody.
3. Create child transforms for driver seat, safe exit point, third-person camera target, and first-person camera target.
4. Add VehicleInteractionManager to a scene object and assign all references.
5. Connect mobile UI buttons to EnterVehicle and ExitVehicle.
6. Subscribe to VehicleOccupancyChanged to switch between on-foot and driving HUD panels.

## Behavior
- Entry requires proximity and a stopped vehicle.
- Player movement is disabled and the player is parented to the driver seat.
- Player renderers are hidden while driving.
- Camera follow target switches to the vehicle.
- Exit is blocked while moving and places the player at the configured exit point.
- This prototype instance controls one assigned vehicle; nearby-vehicle selection is a later task.

## Next
Add nearby vehicle selection, police stop signals, NPC driver response, and a traffic-stop HUD connected to PoliceProcedureManager.
