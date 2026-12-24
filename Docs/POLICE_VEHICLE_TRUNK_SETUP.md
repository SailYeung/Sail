# Police vehicle trunk and equipment

## Included behavior

`PoliceVehicleTrunkController` provides a contextual rear-trunk interaction:
- Open/close the hatch with a short rotation animation.
- Show stored equipment props while stock is available.
- Take an item into the officer's hand socket.
- Place a traffic cone on the ground.
- Return held equipment to its storage slot.
- Track remaining quantity and notify the HUD through events.

The first equipment IDs are:
- `traffic_cone`: can be deployed onto the ground.
- `fire_extinguisher`: can be taken and held; the spray controller supports press-and-hold discharge with a limited canister duration. Return it to the trunk after use.\n- `road_flare`: can be taken and deployed on the ground.\n- `portable_work_light`: can be taken and deployed on the ground.\n- `first_aid_kit` and `barricade_tape`: can be stored and carried as props; their use interactions are not implemented yet.

## Unity setup

1. Add `PoliceVehicleTrunkController` to the patrol car root.
2. Create a rear interaction point at the centre of the bumper and assign **Trunk Interaction Point**.
3. Assign the player root to **Player** and set **Interaction Distance** (start at 2.5 m).
4. Assign the boot lid pivot to **Hatch**. The pivot must be located at the hinge. Tune **Hatch Open Local Euler** to match the vehicle model.
5. Create a **HandSocket** transform on the officer's hand and assign it.
6. Assign **Placement Origin** near the officer's feet/front side. Set the ground layer mask so cones are placed on roads and sidewalks, not on vehicles or props.
7. Add equipment entries:
   - ID: `traffic_cone`, display name: Traffic Cone, quantity: desired stock, stored visual: cone prop in the boot, hand prefab: cone pickup/deployment prefab.
   - ID: `fire_extinguisher`, display name: Fire Extinguisher, quantity: desired stock, stored visual: extinguisher prop in the boot, hand prefab: extinguisher held model.
8. Create contextual mobile buttons and connect:
   - Trunk button → `Interact()`
   - Equipment button → `TakeEquipment("traffic_cone")` or `TakeEquipment("fire_extinguisher")`
   - Place cone button → `DeployHeldEquipment()`
   - Return equipment button → `PlaceHeldEquipment()`
9. Subscribe to `TrunkStateChanged`, `EquipmentChanged`, and `InteractionMessage` to refresh the equipment panel and HUD prompts.\n10. Add `FireExtinguisherUseController` to the officer or held-equipment interaction object. Assign the trunk controller, spray ParticleSystem and AudioSource. Connect a press-and-hold mobile button to `BeginSpray()` on press and `EndSpray()` on release.\n11. Add inventory entries with IDs exactly matching `road_flare`, `portable_work_light`, `first_aid_kit` and `barricade_tape` where required. Assign a suitable hand prefab to each. Road flares and portable work lights use `DeployHeldEquipment()`; other items remain hand-held until returned.

## Model and prefab requirements

- The hatch pivot should rotate around the actual hinge; do not rotate the entire vehicle root.
- Stored visuals are separate child objects under the trunk interior.
- Hand prefabs should have their own scale/orientation tuned for the hand socket.
- The traffic-cone prefab used for deployment should have a collider appropriate for placement and should not contain a Rigidbody that launches it on spawn.
- Keep deployed cones as world objects. A later cleanup/interaction pass can allow officers to pick them up again.

## Current limitations

This is the trunk inventory and prop interaction foundation. Extinguisher discharge is a visual/audio effect with a limited use duration; it does not yet calculate fire suppression, extinguish fire entities or resolve fire incidents. Deployed road flares/work lights are static props; blinking, illumination setup and automatic cleanup still require prefab configuration and follow-up work. There is no vehicle-specific trunk inventory persistence or multiplayer synchronization. Unity prefab wiring, hatch pivot tuning and Android touch testing are still required.
