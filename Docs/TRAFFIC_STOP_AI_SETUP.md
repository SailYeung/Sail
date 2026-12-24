# Traffic stop AI — prototype setup

## Scripts
- `Assets/Scripts/Traffic/CivilianTrafficStopAI.cs`: civilian driver response state machine.
- `Assets/Scripts/Traffic/PoliceSignalEmitter.cs`: detects active patrol lights/siren and signals nearby civilian vehicles.
- `Assets/Scripts/Vehicles/PoliceVehicleController.cs`: exposes emergency-light and siren state.

## Unity scene wiring
1. Add a `NavMeshAgent` and `CivilianTrafficStopAI` to each prototype civilian vehicle root. Bake a drivable NavMesh for the test road network.
2. Assign each civilian vehicle a `pullOverPoint` on a safe roadside bay. The point must be on the baked NavMesh and aligned with the road shoulder.
3. Optionally assign a `fleeRoutePoint` on a safe continuation route, brake lights, and the driver's stopped Animator bool.
4. Add `PoliceSignalEmitter` beside `PoliceVehicleController` on the patrol vehicle. Set the traffic layer mask to civilian traffic layers and tune the scan radius.
5. Test with emergency lights only, siren only, both, and neither. A civilian receives one response per signal event; after release, it can respond to a later stop.
6. Connect the player interaction UI to the traffic-stop procedure and civilian interaction systems. Do not auto-complete a stop when the vehicle stops.

## Current prototype behaviour
- Compliant drivers move to their assigned roadside point, stop, and illuminate brake lights.
- A configurable minority may hesitate and flee after a short delay.
- The player remains responsible for approaching, interacting, checking information, selecting an outcome, and filing any required report.
- Dispatch notification remains optional. No bodycam feature or duty-shift mechanic exists.

## Known prototype limits
This is a gameplay prototype, not a production traffic simulation. NavMeshAgent is used as a simple path-following stand-in; it does not yet provide lane-level vehicle physics, turn signals, obstacle negotiation, traffic-light compliance, jurisdiction-specific driver dialogue, or pursuit coordination. Those require a dedicated road graph/vehicle AI and scene-level integration. Validate NavMeshAgent behaviour on vehicle prefabs before expanding the traffic population.
