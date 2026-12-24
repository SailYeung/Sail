# METRO POLICE — LSPDFR-inspired gameplay direction

## Design decision
METRO POLICE is a mobile, standalone open-world police simulation inspired by the gameplay loop of GTA V LSPDFR. It is not a GTA V mod and will use original code, map, characters, vehicles, UI, names, and assets.

## Explicit exclusions
- No body-worn camera / bodycam feature, button, recording UI, or bodycam activation requirement.
- No mandatory work shifts, clock-in, clock-out, or forced duty schedule.
- No forced automatic completion of a traffic stop; the player performs the interactions.

## Core gameplay loop
1. Freely explore and patrol the city, suburbs, county roads, and highways.
2. Receive dispatch calls through an in-game radio/MDT, or ignore them and continue free patrol.
3. Choose a patrol vehicle and configure lights/siren and equipment.
4. Respond to traffic violations, suspicious vehicles, accidents, disturbances, and priority calls.
5. Conduct player-led stops: signal a vehicle, observe its response, approach, speak to occupants, request/check documents, decide on warning/citation/further investigation/arrest where scenario rules allow, and complete a report when appropriate.
6. Request backup, EMS, fire, tow, or additional units for supported scenarios.
7. Return to free patrol at any time.

## Systems to prioritize
- Dispatch/radio and callout lifecycle, including accept, decline, ignore, cancel, and clear.
- Ambient traffic and pedestrian AI with believable reactions to emergency lights and siren.
- Vehicle stop behavior: pull-over selection, safe stopping, failure to yield, flight, and compliant response.
- Context-sensitive interaction wheel for driver, passenger, vehicle, evidence, and scene.
- MDT with person/vehicle records, warrants/alerts, call history, and report writing.
- Backup and AI partner support.
- Pursuit and traffic-stop escalation, with clear player control and scenario-specific rules.
- Mobile-first HUD with configurable touch controls and scalable panels.

## Traffic stop procedure
Dispatch notification is an optional player action, not a mandatory gate to approaching the vehicle. Bodycam is not part of the game. The procedure manager may record gameplay events for report/mission logic, but this is not a body-worn recording feature.

## Mobile adaptation
Use landscape orientation, scalable touch targets, a radial interaction menu, separate on-foot and driving HUD layouts, configurable sensitivity, and graphics presets for the OnePlus 13. Target stable performance first; high refresh-rate modes can be evaluated after profiling on device.

## IP and originality
Use LSPDFR only as a high-level gameplay reference. Do not copy GTA V assets, Rockstar/LSPDFR branding, proprietary maps, scripts, or UI artwork. Build an original fictional city and original MCPD content.
