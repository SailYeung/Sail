# Mobile Data Terminal (MDT) setup

The MDT is a player-operated in-game records terminal. It uses fictional records configured in the Unity Inspector and does not connect to real police, DMV, warrant, or government systems.

## Components
- `CivilianDriverProfile`: attach to each civilian/vehicle scenario object and configure identity, license, registration, insurance, plate, warrant alert, and vehicle flag.
- `MDTRecordDatabase`: add one scene object and populate its Records list with the profiles available to the current game world.
- `MDTTerminalController`: add to the MDT UI root and assign the database reference.

## UI wiring
Create an MDT panel with:
- Plate input field + Search button → call `SearchPlate(string)`.
- Driver-license input field + Search button → call `SearchDriverLicense(string)`.
- Driver-name input field + Search button → call `SearchDriverName(string)`.
- A result text area that subscribes to `QueryCompleted`.
- A small status/error text area that subscribes to `QueryRejected`.

Use a small UI bridge script or UnityEvent-compatible wrapper to read each input field and call the corresponding public method. Queries are never automatic; the player must open the MDT and press Search.

## Search behaviour
- Plate and license number searches are exact matches after ignoring spaces, hyphens, and letter case.
- Driver-name search is case-insensitive partial matching and may return multiple records.
- Results display date of birth, license status, plate, vehicle description, registration, insurance, warrant alert, and vehicle flag.
- Empty queries and missing database references are rejected with feedback.

## Test data
The profile script includes sample values for prototyping. Replace them in the Inspector and ensure each plate/license number is unique where exact lookup is expected.

## Prototype scene integration

The graybox scene builder now creates an MDT button and a touch-friendly search panel with Plate, License and Name query buttons. The database refreshes from active `CivilianDriverProfile` components before each query. The road traffic spawner assigns distinct fictional driver/vehicle data to each spawned civilian vehicle, so the current traffic population can be queried without manually filling the database list.

## Prototype limitations
The database currently scans a serialized list, suitable for a small prototype dataset. A larger city simulation should use a generated index or streaming record service. The MDT does not yet provide a finished visual prefab, network backend, dispatch integration, or jurisdiction-specific legal validation.
