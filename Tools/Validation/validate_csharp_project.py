#!/usr/bin/env python3
"""Parse Unity C# source and assert key METRO POLICE traffic safety contracts.

This is a syntax/structure check only. It does not replace Unity compilation,
scene execution, physics validation, or Android device testing.
"""
from pathlib import Path
import sys

try:
    from tree_sitter import Language, Parser
    import tree_sitter_c_sharp
except ImportError as exc:
    raise SystemExit("Install tree-sitter and tree-sitter-c-sharp before running") from exc

ROOT = Path(__file__).resolve().parents[2]
CSHARP = ROOT / "Assets"
parser = Parser(Language(tree_sitter_c_sharp.language()))

files = sorted(
    path for path in CSHARP.rglob("*.cs")
    if "Library" not in path.parts and "Temp" not in path.parts
)
if not files:
    raise SystemExit("No Unity C# source files found under Assets")

syntax_errors = []
for path in files:
    source = path.read_bytes()
    tree = parser.parse(source)
    if tree.root_node.has_error:
        errors = []

        def walk(node):
            if node.type == "ERROR" or node.is_missing:
                errors.append(
                    f"{node.type} at {node.start_point.row + 1}:"
                    f"{node.start_point.column + 1}"
                )
            for child in node.children:
                if child.has_error:
                    walk(child)

        walk(tree.root_node)
        syntax_errors.append((path.relative_to(ROOT), errors[:8]))

if syntax_errors:
    for path, errors in syntax_errors:
        print(f"SYNTAX ERROR: {path}")
        for error in errors:
            print(f"  {error}")
    raise SystemExit(f"{len(syntax_errors)} C# file(s) failed syntax parsing")

def read(relative):
    path = ROOT / relative
    if not path.is_file():
        raise SystemExit(f"Required source file missing: {relative}")
    return path.read_text(encoding="utf-8")

signal = read("Assets/Scripts/Traffic/TrafficSignalController.cs")
intersection = read("Assets/Scripts/Traffic/TrafficIntersectionController.cs")
seeder = read("Assets/Scripts/Traffic/TrafficSignalNetworkSeeder.cs")
stop_line = read("Assets/Scripts/Traffic/TrafficStopLine.cs")
traffic_ai = read("Assets/Scripts/Traffic/CivilianRoadTrafficAI.cs")
lane_data = read("Assets/Scripts/Traffic/RoadLaneWaypointData.cs")
route_builder = read("Assets/Scripts/Traffic/RoadTrafficRouteBuilder.cs")
scene_builder = read("Assets/Editor/MetroPolicePrototypeSceneBuilder.cs")
scene_validator = read("Assets/Editor/MetroPolicePrototypeSceneValidator.cs")
police_emitter = read("Assets/Scripts/Traffic/PoliceSignalEmitter.cs")
pursuit_manager = read("Assets/Scripts/Pursuit/PursuitManager.cs")
road_closure = read("Assets/Scripts/Traffic/RoadClosureBarrier.cs")
tow_manager = read("Assets/Scripts/Towing/TowServiceManager.cs")
road_graph = read("Assets/Scripts/Navigation/RoadNavigationGraph.cs")
animation_builder = read("Assets/Editor/OfficerAnimationAssetBuilder.cs")
character_pipeline = read("Assets/Editor/MetroPoliceCharacterAssetPipeline.cs")
model_importer = read("Assets/Editor/MetroPoliceGeneratedModelImporter.cs")
animation_driver = read("Assets/Scripts/Characters/HumanoidAnimationDriver.cs")
character_scene_builder = scene_builder
character_scene_validator = scene_validator
navigation_builder = read("Assets/Editor/MetroPoliceNavigationMeshBuilder.cs")
pedestrian_spawner = read("Assets/Scripts/Characters/PedestrianPopulationSpawner.cs")
dispatch_system = read("Assets/Scripts/Dispatch/DispatchSystem.cs")

contracts = {
    "signal controller exposes active movement state":
        "IsGreenMovement" in signal and "HasValidLampConfiguration" in signal,
    "intersection detects conflicting green movement groups":
        "HasConflictingGreenMovements" in intersection and
        "Conflicting green movements detected" in intersection,
    "intersection has protected arrows and all-red clearance":
        "NorthSouthLeftArrow" in intersection and
        "EastWestLeftArrow" in intersection and
        "EmergencyAllRed" in intersection,
    "seeder validates generated lamps, controllers and stop lines":
        "LastBuildValidationPassed" in seeder and
        "GeneratedStopLineCount" in seeder and
        "HasValidLampConfiguration" in seeder,
    "stop lines can filter by movement":
        "MatchesTurn" in stop_line and "controlledTurn" in stop_line,
    "traffic AI applies turn-specific signal checks":
        "line.MatchesTurn(approachTurn)" in traffic_ai,
    "merge priority is keyed by graph node":
        "mergeData.NodeIndex" in traffic_ai and "LastMergeWinners" in traffic_ai,
    "lane waypoints preserve graph node identity":
        "NodeIndex" in lane_data and "nodeIndex" in lane_data,
    "route builder configures graph node identity":
        "turnDirection, path[i]" in route_builder,
    "scene builder creates traffic signal network":
        "TrafficSignalNetworkSeeder" in scene_builder,
    "scene validator checks runtime signal safety":
        "LastBuildValidationPassed" in scene_validator and
        "HasConflictingGreenMovements" in scene_validator,
    "pursuit escape route refreshes after time and road closure changes":
        "fleeRouteRefreshInterval" in traffic_ai and
        "lastFleeClosureRevision != RoadClosureBarrier.Revision" in traffic_ai,
    "failed pursuit route searches are throttled":
        "nextFleeRouteRefreshTime = Time.time + fleeRouteRefreshInterval" in traffic_ai,
    "emergency traffic can yield without a shoulder":
        "safeLateralOffset >= 0.5f" in traffic_ai and
        "if (!usingShoulder)" in traffic_ai and
        "pullOver = body.position + forward * 2f;" in traffic_ai,
    "in-lane fallback keeps approach point before stop point":
        "bool usingShoulder = foundClearShoulder;" in traffic_ai and
        "float approachDistance = usingShoulder ? 3f : 1f;" in traffic_ai and
        "pullOver = body.position + forward * 2f;" in traffic_ai,
    "emergency yield rejoin retries are throttled":
        "emergencyYieldReleaseTime = Time.time + 0.5f" in traffic_ai,
    "police emitter relays emergency passage signals":
        "ReceiveEmergencyPassageSignal" in police_emitter and
        "ReceivePoliceSignal" in police_emitter,
    "pursuit tracks visual contact and last known position":
        "HasLineOfSightToTarget" in pursuit_manager and
        "LastKnownTargetPosition" in pursuit_manager,
    "active road closure reconfiguration invalidates cached escape routes":
        "if (changed && isActiveAndEnabled) Revision++;" in road_closure,
    "moving road closures invalidate cached escape routes":
        "private void LateUpdate()" in road_closure and
        "Revision++;" in road_closure and "CaptureTransform();" in road_closure,
    "road closure activation and removal update topology revision":
        "Active.Add(this);" in road_closure and
        "Active.Remove(this)" in road_closure,
    "tow recovery aborts safely after prolonged obstruction":
        "towBlockedDuration += Time.deltaTime;" in tow_manager and
        "maximumBlockedWait" in tow_manager and
        "Recovery cancelled safely." in tow_manager,
    "tow movement tolerates destroyed service vehicle":
        "if (towTruck == null) break;" in tow_manager,
    "road graph validates network before replacing active nodes":
        "ValidateRoadNetworkData(data, out string validationError)" in road_graph and
        "Road network contains no nodes." in road_graph,
    "generated turn restrictions are replaced independently of inspector restrictions":
        "generatedTurnRestrictions.Clear();" in road_graph and
        "ContainsTurnRestriction(generatedTurnRestrictions, from, via, to)" in road_graph,
    "character animation builder authors all core movement and interaction states":
        all(name in animation_builder for name in (
            "Officer_Idle", "Officer_Walk", "Officer_Run", "Officer_HandsUp",
            "Officer_Kneel", "Officer_Detained", "Officer_Escorted",
            "Officer_Fleeing", "Officer_Seated", "Officer_Turn")),
    "character animation controller exposes seated and turning parameters":
        '"Seated"' in animation_builder and '"Turning"' in animation_builder and
        "AddActionState(machine, locomotion, \"Seated\"" in animation_builder and
        "AddActionState(machine, locomotion, \"Turning\"" in animation_builder,
    "character driver reads movement and suspect state":
        "characterController.velocity" in animation_driver and
        "navMeshAgent.velocity" in animation_driver and
        "SuspectState.Kneeling" in animation_driver and
        "SuspectState.Escorted" in animation_driver,
    "character pipeline imports both humanoid prefabs and builds shared animations":
        "MetroPoliceGeneratedModelImporter.ImportAndCreatePrefabs();" in character_pipeline and
        "OfficerAnimationAssetBuilder.Build();" in character_pipeline and
        "ValidateCharacters();" in character_pipeline,
    "character pipeline verifies humanoid avatar and required bone mapping":
        "animator.avatar.isValid" in character_pipeline and
        "animator.avatar.isHuman" in character_pipeline and
        "HumanBodyBones.LeftUpperArm" in character_pipeline and
        "HumanBodyBones.RightUpperLeg" in character_pipeline,
    "FBX importer configures officer and civilian as Humanoid":
        "ModelImporterAnimationType.Human" in model_importer and
        "CreateFromThisModel" in model_importer and
        "Officer_Proxy" in model_importer and "Civilian_Proxy" in model_importer,
    "prototype scene builds character assets before creating player":
        "MetroPoliceCharacterAssetPipeline.BuildAll();" in character_scene_builder,
    "scene validator checks all five humanoid character prefabs":
        all(("ValidateCharacterPrefab(\"Assets/Generated/Prefabs/" + name + ".prefab\"") in character_scene_validator
            for name in ("Officer_Proxy", "Civilian_Proxy", "Civilian_Alt_Proxy", "Driver_Proxy", "Suspect_Proxy")) and
        "ValidateHumanoidAnimator" in character_scene_validator,
    "Blender generator exports civilian, driver and suspect skinned variants":
        all(name in read("Tools/Blender/generate_metro_blockout.py") for name in (
            "Civilian_Alt_Proxy", "Driver_Proxy", "Suspect_Proxy", "duplicate_character_variant")),
    "civilian skinning validates normalized joint weights":
        "Civilian skinning: vertex" in read("Tools/Blender/generate_metro_blockout.py") and
        "parent_of.get(best_name)==second_name" in read("Tools/Blender/generate_metro_blockout.py"),
    "Unity importer configures all character variants as Humanoid":
        all(name in model_importer for name in (
            "Civilian_Alt_Proxy", "Driver_Proxy", "Suspect_Proxy")),
    "Unity character pipeline previews all animation clips":
        "AnimationMode.SampleAnimationClip" in character_pipeline and
        "AnimationUtility.GetCurveBindings" in character_pipeline,
    "prototype scene wires nine additive districts without duplicating full city geometry":
        "CreateWorldChunkStreamer(player);" in character_scene_builder and
        'chunk.FindPropertyRelative("sceneName").stringValue = "District_" + x + "_" + z;' in character_scene_builder and
        "chunk.FindPropertyRelative(\"worldCenter\").vector2Value" in character_scene_builder and
        "full-city FBX is an import source only" in character_scene_builder and
        "PrefabUtility.InstantiatePrefab(cityPrefab)" not in character_scene_builder,
    "prototype scene validates complete district streamer configuration":
        "WorldChunkStreamer exists in prototype scene" in character_scene_validator and
        "WorldChunkStreamer has all nine district chunks" in character_scene_validator and
        "WorldChunkStreamer district names cover the 3x3 grid" in character_scene_validator,
    "first playable build pipeline requires city, road graph and five character models":
        all(name in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") for name in (
            "MetroCity_Blockout.fbx", "RoadNetwork.json", "Officer_Proxy.fbx",
            "Civilian_Alt_Proxy.fbx", "Driver_Proxy.fbx", "Suspect_Proxy.fbx")),
    "first playable build pipeline creates districts, scene and validates them":
        "MetroPoliceDistrictSceneBuilder.BuildDistrictScenesForFirstPlayableBuild()" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "MetroPolicePrototypeSceneBuilder.BuildScene();" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "MetroPolicePrototypeSceneValidator.ValidateActiveScene();" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs"),
    "first playable scene is ordered first for Android startup":
        "EnsurePrototypeIsStartupScene();" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "ordered.Insert(0, new EditorBuildSettingsScene(prototypePath, true))" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "Startup scene order verified" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs"),
    "first playable pipeline stops on incomplete character or district imports":
        "if (!AllCharacterPrefabsExist())" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "if (!AllDistrictScenesExist())" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "Assets/Scenes/World/District_" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs"),
    "first playable build runs character, animation and NavMesh validation":
        "MetroPoliceCharacterAssetPipeline.ValidateCharacters();" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "MetroPoliceCharacterAssetPipeline.ValidateAnimationClips();" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "MetroPoliceNavigationMeshBuilder.ValidateActiveScene();" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs"),
    "generated model importer creates all five role prefabs":
        all('CreatePrefab("Assets/Generated/' + name + '.fbx"' in read("Assets/Editor/MetroPoliceGeneratedModelImporter.cs")
            for name in ("Officer_Proxy", "Civilian_Proxy", "Civilian_Alt_Proxy", "Driver_Proxy", "Suspect_Proxy")),
    "NavMesh builder uses static collider geometry and validates triangles":
        "NavMeshCollectGeometry.PhysicsColliders" in navigation_builder and
        "surface.BuildNavMesh();" in navigation_builder and
        "triangulation.vertices.Length < 3" in navigation_builder,
    "additive district scenes bake and validate their own NavMeshData":
        "MetroPoliceNavigationMeshBuilder.BuildForScene(scene)" in read("Assets/Editor/MetroPoliceDistrictSceneBuilder.cs") and
        "surface.navMeshData != null" in read("Assets/Editor/MetroPoliceDistrictSceneBuilder.cs") and
        "FindSurfaceInScene(scene)" in navigation_builder,
    "first playable build rejects partial district generation and NavMesh bake failures":
        "BuildDistrictScenesForFirstPlayableBuild()" in read("Assets/Editor/MetroPoliceFirstPlayableBuildPipeline.cs") and
        "created == 9" in read("Assets/Editor/MetroPoliceDistrictSceneBuilder.cs") and
        "generationFailures == 0" in read("Assets/Editor/MetroPoliceDistrictSceneBuilder.cs") and
        "navMeshFailures == 0" in read("Assets/Editor/MetroPoliceDistrictSceneBuilder.cs") and
        "First playable build must stop." in read("Assets/Editor/MetroPoliceDistrictSceneBuilder.cs"),
    "pedestrian population selects multiple civilian variants":
        "civilianVariants" in pedestrian_spawner and "SelectCivilianPrefab()" in pedestrian_spawner,
    "suspect callouts instantiate the rigged suspect prefab":
        "suspectVisualPrefab" in dispatch_system and "Suspect Humanoid Visual" in dispatch_system,
    "district streamer delays unload and rechecks player position":
        "unloadGracePeriod" in read("Assets/Scripts/World/WorldChunkStreamer.cs") and
        "WaitForSecondsRealtime(unloadGracePeriod)" in read("Assets/Scripts/World/WorldChunkStreamer.cs") and
        "if (IsChunkWanted(sceneName))" in read("Assets/Scripts/World/WorldChunkStreamer.cs"),
    "district streamer reconciles loaded scenes after reactivation":
        "ReconcileLoadedChunks();" in read("Assets/Scripts/World/WorldChunkStreamer.cs") and
        "SceneManager.GetSceneByName(chunk.sceneName)" in read("Assets/Scripts/World/WorldChunkStreamer.cs") and
        "loaded.RemoveWhere(sceneName => !configured.Contains(sceneName))" in read("Assets/Scripts/World/WorldChunkStreamer.cs"),

    "police vehicle supports mobile driving, reverse limits and emergency equipment":
        "MobileJoystick" in read("Assets/Scripts/Vehicles/PoliceVehicleController.cs") and
        "maxReverseSpeed" in read("Assets/Scripts/Vehicles/PoliceVehicleController.cs") and
        "ToggleEmergencyLights" in read("Assets/Scripts/Vehicles/PoliceVehicleController.cs") and
        "ToggleSiren" in read("Assets/Scripts/Vehicles/PoliceVehicleController.cs"),
    "suspect command state machine supports detention, escort and release":
        all(term in read("Assets/Scripts/Police/SuspectBehaviorAI.cs") for term in (
            "SuspectCommand.ShowHands", "SuspectCommand.Kneel", "SuspectState.Detained",
            "SuspectState.Escorted", "SuspectState.Released", "SetOfficerTransform")),
    "traffic stop exposes reportable outcomes and session progression":
        all(term in read("Assets/Scripts/Traffic/TrafficStopSessionManager.cs") for term in (
            "StopOutcome.VerbalWarning", "StopOutcome.Citation",
            "StopOutcome.FurtherInvestigation", "StopOutcome.NoAction", "AdvanceProcedure")),
    "pursuit tracks last known position and visual reacquisition":
        all(term in read("Assets/Scripts/Pursuit/PursuitManager.cs") for term in (
            "LastKnownTargetPosition", "HasVisualContact", "TargetLastSeen",
            "IsSearchingForTarget", "HasLineOfSightToTarget")),
    "air support is gated to active vehicle pursuits and searches last known position":
        all(term in read("Assets/Scripts/Support/PoliceAirSupportManager.cs") for term in (
            "pursuit.State != PursuitState.Active", "lastKnownPosition",
            "lostTargetSearchSeconds", "ReturnToBase")),
    "air support stops live tracking when ground visual contact is lost":
        all(term in read("Assets/Scripts/Support/PoliceAirSupportManager.cs") for term in (
            "if (pursuit.HasVisualContact)", "pursuit.LastKnownTargetPosition",
            "lostTargetTimer += Time.deltaTime", "UpdateAircraft(lastKnownPosition, false)")),
    "patrol trunk validates access and supports take, return and deployment":
        all(term in read("Assets/Scripts/Vehicles/PoliceVehicleTrunkController.cs") for term in (
            "CanReachTrunk()", "TakeEquipment(string id)", "PlaceHeldEquipment()",
            "DeployHeldEquipment()", "AnimateHatch")),
    "humanoid animation bridge maps locomotion and police interaction states":
        all(term in animation_driver for term in (
            "Speed", "Grounded", "HandsUp", "Kneeling", "Detained",
            "Escorted", "Fleeing", "Seated", "Turning")),

}

failed = [name for name, passed in contracts.items() if not passed]
if failed:
    for name in failed:
        print(f"CONTRACT FAILED: {name}")
    raise SystemExit(f"{len(failed)} traffic source contract(s) failed")

print(f"C# syntax OK: {len(files)} files parsed with tree-sitter-c-sharp")
print(f"Traffic source contracts OK: {len(contracts)} checks")
print("NOTE: Unity compile, Play Mode, physics, and Android tests remain separate.")
