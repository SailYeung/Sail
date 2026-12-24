# METRO POLICE — Game Design Document

## 1. Product vision
A high-fidelity, single-player, open-world police simulator for Android. The player freely explores a fictional metropolitan area, patrols roads, responds to optional dispatch calls, performs traffic stops, investigates incidents, and completes reports.

**The game has no work shifts or mandatory work schedule.** There is no clock-in, clock-out, or forced end-of-day loop. Players can patrol, pause, return to the station, or ignore optional calls at any time.

## 2. Target device
Initial reference device: OnePlus 13.
- Android phone, high-performance flagship class.
- Target stable 60 FPS where thermals and scene complexity allow.
- Scalable graphics presets; 30 FPS fallback.
- Touch-first UI with large, reachable controls.
- Landscape orientation.
- Dynamic resolution and URP quality tiers.

## 3. Core loop
Free roam → observe the city → choose to initiate a lawful stop or accept a dispatch call → interact with people and vehicles → collect information/evidence → resolve the incident → complete a report → continue patrolling.

No mandatory schedule is part of this loop.

## 4. Camera and controls
- Third-person follow camera as default.
- First-person camera toggle planned.
- Left virtual joystick for movement.
- Right-side drag area for camera look.
- Context-sensitive interaction button.
- Dedicated sprint, enter/exit vehicle, siren, and vehicle controls.
- Vehicle controls: steering, throttle, brake/reverse, handbrake, siren, lights.

## 5. World
A fictional city with connected districts:
- Downtown and commercial streets.
- Residential neighborhoods.
- Industrial and port district.
- Highway network and service areas.
- Airport and coastal district.
- Surrounding rural roads and small towns.

The initial prototype should use one compact test district, not the entire city.

## 6. Police gameplay
### Patrol
Free driving and walking, visible traffic violations, vehicle incidents, and optional dispatch calls.

### Traffic stop
Approach vehicle, signal it to stop, park safely, exit patrol vehicle, approach driver, communicate, check identification and vehicle records, then select an appropriate lawful outcome.

### Pedestrian interaction
Contextual dialogue, identity checks where justified, witness statements, and incident notes.

### Arrest and custody
Only when the game scenario establishes a valid legal basis. Record the reason, inventory relevant evidence, transport the suspect, and complete custody paperwork.

### Incident investigation
Secure the scene, speak to witnesses, photograph evidence, record findings, and submit a report.

## 7. Dispatch
Dispatch is optional and event-driven. Calls may be accepted, declined, or left pending. Incident frequency should adapt to district, traffic density, and recent world activity. Avoid spawning events directly beside the player or repeating the same event too frequently.

Initial incident types:
- Traffic collision.
- Speeding complaint.
- Disabled vehicle.
- Noise complaint.
- Shop theft report.
- Suspicious activity report.

## 8. Realism and scoring
Score the quality of decisions, not aggression. Reward correct procedure, evidence handling, accurate reports, proportionate responses, and safe driving. Penalize unjustified stops, searches, detentions, and use of force.

## 9. Progression
Progression unlocks districts, patrol vehicle variants, uniforms, specialist equipment, and investigative tools. Avoid pay-to-win enforcement advantages.

## 10. Mobile performance
- URP with baked lighting where practical.
- LODs and occlusion culling.
- Traffic and pedestrian simulation with distance-based activation.
- Pool vehicles, pedestrians, and incident objects.
- Limit real-time shadow casters.
- Quality presets and frame-rate options.
- Save settings and progress locally.

## 11. MVP scope
The first playable build should include:
1. One small city test district.
2. Third-person player movement.
3. Mobile joystick and touch buttons.
4. One drivable patrol vehicle.
5. Enter/exit vehicle.
6. One simple traffic stop interaction.
7. Dispatch with a few optional incident types.
8. Local settings and basic save data.

## 12. Explicit exclusions
- No work shifts.
- No clock-in or clock-out.
- No mandatory daily schedule.
- No forced end-of-shift screen.
- No multiplayer in the initial release.
