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

## Unity character build pipeline

After the Blender workflow generates both `Officer_Proxy.fbx` and `Civilian_Proxy.fbx`, copy them into `Assets/Generated/` in the Unity project. Then run:

1. `METRO POLICE → Characters → Build All Character Assets`
2. `METRO POLICE → Characters → Validate Character Assets` (also run independently after changing FBX import settings).

The pipeline creates officer/civilian prefabs, builds the shared Mecanim controller and prototype clips, assigns the Humanoid Avatars and animation driver, then checks the required mapped bones and controller references. The controller includes idle/walk/run, hands-up, kneeling, detained, escorted, fleeing, seated and turning states. Seated and turning are exposed through `HumanoidAnimationDriver.SetSeated` and `SetTurning`; they are not automatically invoked by gameplay until a vehicle/turning animation event calls them.

This is a repeatable Unity Editor asset setup step, not a substitute for reviewing the skinned mesh, Avatar mapping, clip transitions and actual motion in the Animation/Animator windows. The generated proxy remains placeholder geometry; do not treat it as final realistic character art.

## 7. Asset production status
This repository currently stores scripts and documentation. A Git commit cannot create finished 3D meshes, textures, animation clips, Unity scenes or baked NavMesh data. Those assets must be authored/imported and configured in Unity. Do not mark a character or map milestone complete until the actual Unity assets and in-editor tests exist.


## Runtime character bridges

- `HumanoidAnimationDriver` reads CharacterController, NavMeshAgent or Rigidbody velocity and drives the shared Mecanim parameters `Speed` and `Grounded`.
- When a `SuspectBehaviorAI` is assigned, it also drives `HandsUp`, `Kneeling`, `Detained`, `Escorted` and `Fleeing` parameters.
- `PedestrianWanderAI` uses a baked NavMesh to wander inside a configured radius and moves away from nearby patrol vehicles when emergency lights or siren are active.
- These scripts are animation/AI bridges only. They do not create animation clips, final character meshes, Avatar assets, pedestrian prefabs or baked NavMesh data.


## Building scope rule

Ordinary buildings are exterior-only environment models, consistent with the GTA V-style presentation target. Build their exterior massing, facade, windows, roofline and visible street-level details only. Do not create interior rooms, furniture, stairwells, interior lighting or walkable interiors. A separate interior is allowed only for a specifically designated main-story location when gameplay requires entry. This rule applies to procedural generation, modular kits, district exports and future environment art.
