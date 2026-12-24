# Detainee escort and transport setup

This is a gameplay prototype for moving a detained NPC from a scene to a patrol vehicle and then to a station drop-off. It is not a jurisdiction-specific custody procedure guide.

## Required scene objects
- Suspect NPC with a NavMeshAgent and SuspectBehaviorAI.
- DetaineeTransportController on the same NPC.
- Player/officer Transform.
- Patrol vehicle Rigidbody.
- A child Transform inside the vehicle for the detainee seat.
- A station drop-off Transform positioned on or near a baked NavMesh.

## Inspector wiring
On DetaineeTransportController assign:
- Suspect: the NPC's SuspectBehaviorAI (auto-found on the same object if omitted).
- Officer: the player Transform.
- Transport Seat: the designated rear-seat anchor.
- Transport Vehicle Body: the patrol vehicle Rigidbody.
- Station Drop Off: the station arrival point.

Tune load distance, follow distance, destination refresh, and maximum vehicle speed for the scene.

## Player interaction flow
1. Detain the suspect through the existing SuspectCommandController.
2. Call BeginEscort to switch a detained subject into escorted state.
3. Keep the officer moving; the suspect NavMeshAgent follows at the configured distance.
4. Bring the suspect to the stopped patrol vehicle and call LoadIntoTransport.
5. Drive to the station, stop, then call UnloadAtStation.
6. Call CompleteBooking after the subject reaches the station drop-off.

## Safety and state checks
- Escort requires a detained subject and a valid NavMeshAgent.
- Loading requires a detained/escorted subject, proximity to the seat, and a stopped vehicle.
- Unloading requires the subject to be loaded, a configured station point, and a stopped vehicle.
- The NPC is parented to the seat while transported; its NavMeshAgent is disabled until unloading.

## Prototype limitations
This implementation does not yet include a physical handcuff animation, door opening/closing, seatbelt or restraint visuals, vehicle door collision logic, station interior navigation, booking UI, evidence/property inventory, or a full custody report. Add animation events and vehicle-door interaction in a later milestone. Ensure the seat anchor and station point are correctly placed in the Unity scene.
