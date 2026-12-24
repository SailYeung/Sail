# Patrol vehicle prototype setup

## Scene builder

After importing generated city/officer FBX assets and creating prefabs, run:

1. **METRO POLICE → Build Officer Prototype Animations** (optional first-pass animation clips and Mecanim controller).
2. **METRO POLICE → Build Graybox Prototype Scene**.

The scene builder creates a simple police sedan proxy with:
- Rigidbody and a single body collision box.
- Decorative wheels, cabin, hood and bumpers.
- Driver seat, exit point, third-person camera target and first-person camera target.
- Two alternating emergency point lights.
- A procedural, synthesized siren tone (no external audio asset required); lights and siren continue operating if the officer exits the parked vehicle.
- Touch steering joystick, gas, brake and handbrake controls.
- Separate enter/exit, emergency lights and siren controls.
- A shared CAMERA button switches between third-person and first-person views on foot and in the patrol vehicle; exiting restores the officer's first-person camera anchor.
- Automatic switch between on-foot and driving HUD groups.

## Prototype limitations

The sedan is a physics proxy, not a final vehicle model. Wheels are decorative; there is no suspension, wheel collider, tire friction model, damage, vehicle deformation, or transmission simulation. Steering and lateral grip are simplified Rigidbody forces. The procedural siren is a temporary synthesized tone, not a recorded real-world siren. The lights alternate as a basic red/blue pattern.

The officer animation builder creates transform-curve placeholder clips for idle, walk, run, hands-up, kneeling, detained and escorted states, plus a Speed blend tree and boolean state transitions. The proxy skeleton uses approximate weights; inspect all deformations in Unity and replace the clips with production animation or motion capture before release.

The editor menu scripts and gameplay components have not yet been executed in a Unity Editor session. Verify imports, compile errors, avatar mapping, collision setup, touch layout and vehicle handling in the target Android build.
