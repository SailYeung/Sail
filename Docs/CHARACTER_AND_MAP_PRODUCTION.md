# Character & Open-World Map Production

This is now the active production priority. Dispatch feature expansion is paused until the first playable character and map blockout exist.

## 1. Production order

1. Build the player police officer character and core humanoid rig.
2. Reuse that rig for civilian, driver, witness and suspect variants.
3. Create one complete city test district with roads, sidewalks, buildings and navigation.
4. Add surrounding districts and highway links.
5. Add distant rural roads and small towns after the city core works.

Do not build unrelated gameplay, interiors or management features during this phase.

## 2. Character set

### Shared humanoid base
- One consistent human scale and skeleton for all human characters.
- Humanoid rig compatible with Unity Mecanim.
- Required locomotion: idle, walk, jog/run, turn, stop and basic seated pose.
- Interaction poses: hands visible/raised, turn around, kneel, detained/escorted.
- Root motion is not required for basic movement; locomotion should remain compatible with NavMeshAgent movement.
- Use LODs and simple materials suitable for Android.

### First character variants
1. Player officer: original US-style patrol uniform, duty belt, boots and optional cap.
2. Civilian: reusable body and clothing variations.
3. Driver: civilian rig with seated pose and vehicle-seat alignment.
4. Suspect: civilian rig with restrained/escorted animation states.

Variants should reuse meshes, materials and animation wherever possible. Do not create a separate skeleton for every NPC.

### Visual direction
- Grounded contemporary American metropolitan setting.
- Realistic human proportions and restrained material response.
- Original uniforms, badges, names and insignia; do not reproduce real agency marks or copyrighted game assets.
- Keep character silhouettes readable on a phone screen.

## 3. Map layout

The fictional Metro City world is built as connected playable regions:

- Downtown: dense grid streets, commercial blocks and civic buildings.
- Residential: low-rise homes, apartment blocks, schools and local roads.
- Industrial/port: warehouses, freight roads and service yards.
- Highway: multi-lane mainline, interchanges, ramps and service areas.
- Airport/coastal: perimeter roads, terminal surroundings and waterfront routes.
- Outskirts: rural connectors and one small town.

### First playable map
Build only a compact downtown/residential edge district first:
- One primary arterial road.
- A small connected street grid.
- One intersection with traffic lights.
- Sidewalks and pedestrian crossings.
- A few non-enterable exterior building shells; no interior geometry or decoration.
- One police vehicle spawn/parking area.
- Several pedestrian navigation areas.
- A small number of callout spawn anchors.

The first map must support walking, driving, traffic stops and NPC navigation before expanding its footprint.

## 4. World construction and performance
- Use modular road, sidewalk, curb and building pieces.
- Split the world into additive scene sectors with clear boundaries.
- Load nearby sectors and unload distant sectors with a safety margin to avoid visible popping.
- Keep road connections aligned across sector boundaries.
- Bake lighting where possible; use LODs and occlusion culling.
- Pool pedestrians and vehicles; reduce AI update frequency with distance.
- Keep high-detail collision meshes near the player only.

## 5. Unity project structure
Suggested asset organization:
- Assets/Characters/Player/
- Assets/Characters/Civilians/
- Assets/Characters/Police/
- Assets/Animations/Humanoid/
- Assets/Environment/City/Buildings/
- Assets/Environment/City/Roads/
- Assets/Environment/City/Props/
- Assets/Scenes/World/Sectors/
- Assets/Scenes/World/Navigation/

## 6. Acceptance criteria
Character milestone:
- Player character can move with the existing 360-degree joystick.
- Camera framing works in third-person.
- Character can enter/exit the existing patrol vehicle workflow.
- A civilian prefab can navigate on a baked NavMesh and use the shared humanoid rig.

Map milestone:
- One continuous test district is walkable and drivable.
- Roads connect without gaps or blocked intersections.
- NavMesh supports pedestrians and the current suspect/backup behaviours.
- Sector boundaries do not break roads or navigation.
- The test district remains performant on the OnePlus 13 target.

## Unity character and first-world build pipeline

The Blender workflow generates:
- `Officer_Proxy.fbx`: uniform, vest, duty belt, badge, radio, holster, cap, boots and a deform rig.
- `Civilian_Proxy.fbx` and `Civilian_Alt_Proxy.fbx`: civilian outfit variants.
- `Driver_Proxy.fbx`: driver appearance variant.
- `Suspect_Proxy.fbx`: suspect appearance variant.
- Nine district FBX models, the city FBX and the directed `RoadNetwork.json`.

Copy the full generated artifact contents into Unity at `Assets/Generated/`, preserving the `Districts/` folder. Then run the single entry point:

`METRO POLICE → Build First Playable World (All Steps)`

It imports all FBX models, creates Humanoid prefabs, generates the shared Mecanim clips/controller, validates avatar bone mappings, creates nine additive district scenes, builds the first prototype scene, bakes the NavMesh before dynamic actors are spawned, and runs scene/district validation.

Useful individual commands:
- `METRO POLICE → Characters → Build All Character Assets`
- `METRO POLICE → Characters → Validate Character Assets`
- `METRO POLICE → Characters → Validate and Preview Animation Clips`
- `METRO POLICE → World → Build Navigation Mesh`
- `METRO POLICE → World → Validate Navigation Mesh`
- `METRO POLICE → Validate Active Prototype Scene`

The shared Mecanim controller includes idle/walk/run, hands-up, kneeling, detained, escorted, fleeing, seated and turning states. `HumanoidAnimationDriver` derives seated state from the suspect's transported state and triggers a short in-place turn when the character rotates while nearly stationary. The Editor preview command checks every clip's transform bindings and samples the clips on all five Humanoid prefabs. It is not a Play Mode test.

**Art-quality boundary:** these are improved procedural prototype models with layered uniform details, procedural fabric micro-surface, normalized joint weights and outfit/proportion variants. They are not photorealistic final characters, scanned faces, mocap animation or production-grade facial rigs. Final realism still requires detailed sculpted anatomy, UVs, authored texture maps, facial topology and motion-capture cleanup. Do not mark that art milestone complete until those assets replace the proxies and are reviewed in Unity.

## 7. Asset production status
The repository now contains procedural Blender generation for the first city, district chunks, rigged character prototypes and civilian outfit variants, plus Unity Editor import/build/validation tooling. Generated binaries are delivered as a GitHub Actions artifact rather than committed into the source tree. Unity still must import the artifact, create the actual Prefabs/Scenes/Animator assets and bake the NavMesh. Do not mark those Unity milestones complete until the Editor pipeline and Play Mode checks have actually run.


## Runtime character bridges

- `HumanoidAnimationDriver` reads CharacterController, NavMeshAgent or Rigidbody velocity and drives the shared Mecanim parameters `Speed` and `Grounded`.
- When a `SuspectBehaviorAI` is assigned, it also drives `HandsUp`, `Kneeling`, `Detained`, `Escorted`, `Fleeing` and `Seated` parameters; low-speed in-place rotation drives `Turning`.
- `PedestrianWanderAI` uses a baked NavMesh to wander inside a configured radius and moves away from nearby patrol vehicles when emergency lights or siren are active.
- These scripts are animation/AI bridges only. They do not create animation clips, final character meshes, Avatar assets, pedestrian prefabs or baked NavMesh data.


## Building scope rule

Ordinary buildings are exterior-only environment models, consistent with the GTA V-style presentation target. Build their exterior massing, facade, windows, roofline and visible street-level details only. Do not create interior rooms, furniture, stairwells, interior lighting or walkable interiors. A separate interior is allowed only for a specifically designated main-story location when gameplay requires entry. This rule applies to procedural generation, modular kits, district exports and future environment art.


## First playable world: import and validation gate

The Blender workflow artifact must be copied into Unity at `Assets/Generated/` while preserving the `Districts/` subfolder. Required character FBX files are `Officer_Proxy.fbx`, `Civilian_Proxy.fbx`, `Civilian_Alt_Proxy.fbx`, `Driver_Proxy.fbx`, and `Suspect_Proxy.fbx`. The generated-model importer creates a prefab for each role and creates static district prefabs from the nine district FBX files.

Run `METRO POLICE/Build First Playable World (All Steps)` in Unity Editor. The pipeline imports models, builds five Humanoid prefabs and shared animation clips, creates the nine additive district scenes, creates the prototype scene, bakes the static-collider NavMesh, then validates scene references, Humanoid Avatar mappings, all ten animation clip bindings, NavMesh samples and district Build Settings registration.

Before accepting the first playable build, manually verify in Unity Play Mode:

- Officer joystick movement, camera follow, walk/run transitions and interaction poses.
- Civilian and suspect variants render with their own embedded outfit textures.
- Driver is seated inside traffic vehicles and remains seated while the vehicle moves.
- Suspect and backup NavMesh paths reach the player and do not cross building shells or road barriers incorrectly.
- Police vehicle entry/exit, driving, emergency lights/siren and camera switching.
- Traffic lights, traffic stop, pursuit target tracking, air support tracking and tow interaction.
- Additive district seams, collision continuity and mobile frame pacing.

The automated source checks do not execute Unity Editor, bake the NavMesh, sample actual deformations in Play Mode, test vehicle physics, or build an Android APK. These remain explicit acceptance gates; do not mark them complete until a Unity runner or local Editor produces logs and a tested build.
