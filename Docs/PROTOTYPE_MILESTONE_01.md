# Prototype Milestone 01 — Player and traffic-stop foundation

This milestone adds a player-driven traffic-stop procedure tracker to the existing Unity starter scripts.

## New module
- `Assets/Scripts/Police/PoliceProcedureManager.cs`
- Tracks a traffic stop as explicit player actions rather than a one-button arrest.
- Records the reason for the stop, dispatch notification, body-camera activation, contact, document request/check, selected outcome, and report.
- Blocks out-of-order actions and missing required information.
- Exposes `StageChanged` and `ProcedureBlocked` events for a future mobile HUD.

## Unity scene wiring
1. Create an empty GameObject named `PoliceProcedureManager`.
2. Add the `PoliceProcedureManager` component.
3. Add a simple UI panel with buttons for the procedure actions.
4. Connect each button's OnClick event to the matching public method.
5. Subscribe a HUD controller to `StageChanged` and `ProcedureBlocked` to show progress and validation messages.
6. This is a prototype rule set. Make dispatch and body-camera requirements configurable per scenario before building varied jurisdictions or call types.

## Current prototype boundary
This module does not yet implement vehicle targeting, physical officer approach, document database lookup, NPC dialogue, citation printing, arrest, or report persistence. Those are the next integration tasks.
