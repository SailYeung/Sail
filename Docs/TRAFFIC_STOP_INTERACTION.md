# Player-led traffic-stop interaction

## Added scripts
- `CivilianDriverProfile.cs`: per-NPC identity, license, registration, insurance, and scenario alert data.
- `TrafficStopInteractionController.cs`: player-triggered contact, document request/check, outcome selection, and report submission.
- `CivilianTrafficStopAI.cs`: vehicle yielding/stopped/fleeing behaviour.
- `PoliceSignalEmitter.cs`: relays patrol lights and siren to nearby traffic.

## Unity wiring
1. Add `CivilianDriverProfile` and `CivilianTrafficStopAI` to the civilian vehicle root (or a shared root).
2. Add `TrafficStopInteractionController` to the interaction target or vehicle root.
3. Assign the player Transform, traffic AI, driver profile, and the active `PoliceProcedureManager`.
4. Set the controller's interaction distance to match the driver's window interaction point. For better positioning, use a dedicated child Transform at the window as the controller object.
5. Connect mobile UI buttons to public methods:
   - Contact: `BeginContact()`
   - Request documents: `RequestDocuments()`
   - Check documents: `CheckDocuments()`
   - Outcome buttons: `SelectPlayerOutcome(StopOutcome, explanation)`
   - Submit report: `SubmitReport(summary)`

## Player-controlled sequence
The player activates emergency lights/siren, the NPC reacts, and the player initiates the stop with a reason. Once the NPC vehicle is stopped, the player physically approaches and chooses when to make contact. The player then requests documents, runs the fictional in-game record check, chooses an outcome, and submits the report. Dispatch notification is optional. No step is auto-completed by the NPC.

## Prototype scene integration

The graybox scene builder automatically discovers a nearby pulled-over civilian sedan and displays the mobile traffic-stop panel. The panel now exposes four player-selected outcomes after the record check: verbal warning, citation, further investigation, and no action. The player then files the report to release the compliant driver.

## Data and simulation boundaries
Driver records and alerts are authored fictional scenario data; this prototype does not connect to real law-enforcement databases and does not encode jurisdiction-specific legal advice. The current document check is a single summary string. Separate license, registration, insurance, warrant, and vehicle-alert MDT panels are a planned UI task.
