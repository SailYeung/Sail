# Suspect interaction setup

This prototype adds player-issued verbal commands and a configurable suspect response state machine. It is a fictional gameplay system, not a real-world use-of-force or arrest procedure guide.

## Scene setup
1. Add `SuspectBehaviorAI` to a civilian NPC.
2. Set its disposition and response probabilities in the Inspector.
3. Add `SuspectCommandController` to a scene interaction manager.
4. Assign the player Transform and set the active suspect through `SetActiveSuspect`.
5. Connect mobile UI buttons to the public controller methods.

## Suggested mobile interaction panel
- Stop
- Show hands
- Turn around
- Kneel
- Stand
- Stay
- Follow officer
- Detain
- Release

These are contextual action buttons on the right side of the screen. Character movement remains on the existing single 360-degree virtual joystick.

## Behaviour
- Cooperative, nervous, and defiant profiles are tuned with response probabilities.
- A failed compliance roll can result in refusal or flight.
- Turn-around and kneel commands require hands to be visible first.
- Detention is accepted only while the suspect is kneeling.
- Follow-officer and release are available after detention.
- Events expose state changes and text feedback for UI and mission systems.

## Prototype limitations
This is a state/interaction prototype. It does not yet animate hand poses, kneeling, cuffing, walking escort, navigation, surrender transitions, or synchronized multiplayer. Hook the state events to Animator parameters and a navigation/escort component in a later milestone. Probabilities should be balanced with playtesting.
