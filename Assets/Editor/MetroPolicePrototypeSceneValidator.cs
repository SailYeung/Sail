#if UNITY_EDITOR
using MetroPolice.Dispatch;
using MetroPolice.Interaction;
using MetroPolice.Navigation;
using MetroPolice.Player;
using MetroPolice.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

namespace MetroPolice.EditorTools
{
    /// <summary>Checks the authored prototype scene's key serialized references before Play mode.</summary>
    public static class MetroPolicePrototypeSceneValidator
    {
        [MenuItem("METRO POLICE/Validate Active Prototype Scene")]
        public static void ValidateActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[METRO POLICE] Save/open a prototype scene before validation.");
                return;
            }

            int errors = 0;
            int warnings = 0;
            var player = Object.FindFirstObjectByType<ThirdPersonMobileController>();
            var camera = Object.FindFirstObjectByType<ThirdPersonCameraRig>();
            var graph = Object.FindFirstObjectByType<RoadNavigationGraph>();
            var minimap = Object.FindFirstObjectByType<MobileMinimapController>();
            var vehicle = Object.FindFirstObjectByType<VehicleInteractionManager>();
            var dispatch = Object.FindFirstObjectByType<DispatchSystem>();
            var dispatchHud = Object.FindFirstObjectByType<DispatchMobileHudController>();
            var trafficStopHud = Object.FindFirstObjectByType<MetroPolice.Traffic.TrafficStopSessionManager>();
            var trafficSpawner = Object.FindFirstObjectByType<MetroPolice.Traffic.RoadTrafficSpawner>();
            var trafficSignalSeeder = Object.FindFirstObjectByType<MetroPolice.Traffic.TrafficSignalNetworkSeeder>();
            var pursuitHud = Object.FindFirstObjectByType<MetroPolice.HUD.PursuitMobileHudController>();
            var towHud = Object.FindFirstObjectByType<MetroPolice.Towing.TowServiceManager>();
            var policeAirSupport = Object.FindFirstObjectByType<MetroPolice.Support.PoliceAirSupportManager>();
            var backupHud = Object.FindFirstObjectByType<MetroPolice.HUD.BackupMobileHudController>();
            var backupManager = Object.FindFirstObjectByType<MetroPolice.Support.BackupRequestManager>();
            var suspectHud = Object.FindFirstObjectByType<MetroPolice.HUD.SuspectInteractionHudController>();
            var mdtHud = Object.FindFirstObjectByType<MetroPolice.HUD.MDTMobileHudController>();
            var mdtTerminal = Object.FindFirstObjectByType<MetroPolice.MDT.MDTTerminalController>();
            var mdtDatabase = Object.FindFirstObjectByType<MetroPolice.MDT.MDTRecordDatabase>();
            var dispatchNavigation = Object.FindFirstObjectByType<DispatchNavigationBridge>();
            var spawnSeeder = Object.FindFirstObjectByType<MetroPolice.World.DispatchSpawnPointSeeder>();
            var vehicleInput = Object.FindFirstObjectByType<MetroPolice.Vehicles.VehicleMobileInputBridge>();
            var detaineeTransportHud = Object.FindFirstObjectByType<MetroPolice.HUD.DetaineeTransportHudController>();
            var roadblockHud = Object.FindFirstObjectByType<MetroPolice.HUD.RoadblockDeploymentHudController>();
            var trunk = Object.FindFirstObjectByType<MetroPolice.Vehicles.PoliceVehicleTrunkController>();
            var trunkHud = Object.FindFirstObjectByType<MetroPolice.HUD.PoliceTrunkMobileHudController>();
            var navMeshSurface = Object.FindFirstObjectByType<Unity.AI.Navigation.NavMeshSurface>();
            var worldStreamer = Object.FindFirstObjectByType<MetroPolice.World.WorldChunkStreamer>();

            Check(player != null, "ThirdPersonMobileController exists", ref errors);
            Check(worldStreamer != null, "WorldChunkStreamer exists in prototype scene", ref errors);
            if (worldStreamer != null)
            {
                var streamerSerialized = new SerializedObject(worldStreamer);
                var chunkList = streamerSerialized.FindProperty("chunks");
                Check(chunkList != null && chunkList.isArray && chunkList.arraySize == 9,
                    "WorldChunkStreamer has all nine district chunks", ref errors);
                CheckReference(worldStreamer, "player", ref errors);
                if (chunkList != null && chunkList.isArray)
                {
                    var expected = new System.Collections.Generic.HashSet<string>();
                    for (int x = 0; x < 3; x++)
                    for (int z = 0; z < 3; z++)
                        expected.Add("District_" + x + "_" + z);
                    for (int i = 0; i < chunkList.arraySize; i++)
                    {
                        string sceneName = chunkList.GetArrayElementAtIndex(i)
                            .FindPropertyRelative("sceneName").stringValue;
                        if (!expected.Remove(sceneName))
                        {
                            errors++;
                            Debug.LogError("[METRO POLICE] WorldChunkStreamer has an unknown or duplicate district: " + sceneName);
                        }
                    }
                    Check(expected.Count == 0, "WorldChunkStreamer district names cover the 3x3 grid", ref errors);
                }
            }
            Check(camera != null, "ThirdPersonCameraRig exists", ref errors);
            Check(graph != null, "RoadNavigationGraph exists", ref errors);
            Check(minimap != null, "MobileMinimapController exists", ref errors);
            Check(vehicle != null, "VehicleInteractionManager exists", ref errors);
            Check(dispatch != null, "DispatchSystem exists", ref errors);
            Check(dispatchHud != null, "DispatchMobileHudController exists", ref errors);
            Check(trafficStopHud != null, "TrafficStopSessionManager exists", ref errors);
            Check(trafficSpawner != null, "RoadTrafficSpawner exists", ref errors);
            Check(trafficSignalSeeder != null, "TrafficSignalNetworkSeeder exists", ref errors);
            Check(pursuitHud != null, "PursuitMobileHudController exists", ref errors);
            Check(towHud != null, "TowServiceManager exists", ref errors);
            Check(policeAirSupport != null, "PoliceAirSupportManager exists", ref errors);
            Check(backupHud != null, "BackupMobileHudController exists", ref errors);
            Check(backupManager != null, "BackupRequestManager exists", ref errors);
            Check(suspectHud != null, "SuspectInteractionHudController exists", ref errors);
            Check(mdtHud != null, "MDTMobileHudController exists", ref errors);
            Check(mdtTerminal != null, "MDTTerminalController exists", ref errors);
            Check(mdtDatabase != null, "MDTRecordDatabase exists", ref errors);
            Check(dispatchNavigation != null, "DispatchNavigationBridge exists", ref errors);
            Check(spawnSeeder != null, "DispatchSpawnPointSeeder exists", ref errors);
            Check(vehicleInput != null, "VehicleMobileInputBridge exists", ref errors);
            Check(detaineeTransportHud != null, "DetaineeTransportHudController exists", ref errors);
            Check(roadblockHud != null, "RoadblockDeploymentHudController exists", ref errors);
            Check(trunk != null, "PoliceVehicleTrunkController exists", ref errors);
            Check(trunkHud != null, "PoliceTrunkMobileHudController exists", ref errors);
            if (navMeshSurface == null)
            {
                warnings++;
                Debug.LogWarning("[METRO POLICE] NavMeshSurface is missing. Run METRO POLICE/Build Navigation Mesh before testing suspect escort and backup pathfinding.");
            }
            else
            {
                int bakedVertices = NavMesh.CalculateTriangulation().vertices.Length;
                if (bakedVertices < 3)
                {
                    warnings++;
                    Debug.LogWarning("[METRO POLICE] NavMeshSurface exists but no baked NavMesh triangles were found. Run METRO POLICE/Build Navigation Mesh and verify walkable geometry.");
                }
                else
                {
                    Debug.Log("[METRO POLICE] Baked NavMesh geometry detected (" + bakedVertices + " vertices). This does not guarantee every suspect/backup spawn point is reachable.");
                }
            }

            if (player != null)
            {
                CheckReference(player, "movementJoystick", ref errors);
                CheckReference(player, "sprintButton", ref errors);
                CheckReference(player, "cameraTransform", ref errors);
            }
            if (camera != null)
            {
                CheckReference(camera, "followTarget", ref errors);
                CheckReference(camera, "firstPersonTarget", ref errors);
                CheckReference(camera, "controlledCamera", ref errors);
                CheckReference(camera, "lookArea", ref errors);
            }
            if (graph != null) CheckReference(graph, "roadNetworkJson", ref errors);
            if (trafficSignalSeeder != null)
            {
                CheckReference(trafficSignalSeeder, "roadGraph", ref errors);
                if (Application.isPlaying)
                {
                    Check(trafficSignalSeeder.LastBuildValidationPassed,
                        "Generated traffic signal network passed runtime structure validation",
                        ref errors);
                    Check(trafficSignalSeeder.GeneratedIntersectionCount > 0,
                        "Signalized intersections were generated (" +
                        trafficSignalSeeder.GeneratedIntersectionCount + ")", ref errors);
                    Check(trafficSignalSeeder.GeneratedSignalCount > 0,
                        "Traffic signal heads were generated (" +
                        trafficSignalSeeder.GeneratedSignalCount + ")", ref errors);
                    Check(trafficSignalSeeder.GeneratedStopLineCount >=
                        trafficSignalSeeder.GeneratedSignalCount,
                        "Approach stop lines were generated (" +
                        trafficSignalSeeder.GeneratedStopLineCount + ")", ref errors);

                    var intersections = Object.FindObjectsByType<
                        MetroPolice.Traffic.TrafficIntersectionController>(
                        FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    for (int i = 0; i < intersections.Length; i++)
                    {
                        Check(intersections[i].HasValidSignalGroups,
                            "Intersection " + intersections[i].name +
                            " has all four movement groups", ref errors);
                        Check(!intersections[i].HasConflictingGreenMovements,
                            "Intersection " + intersections[i].name +
                            " has no conflicting green movements", ref errors);
                    }
                }
                else
                {
                    Debug.Log("[METRO POLICE] Signal network runtime checks are deferred until Play Mode.");
                }
            }
            if (minimap != null)
            {
                CheckReference(minimap, "player", ref errors);
                CheckReference(minimap, "minimapCamera", ref errors);
                CheckReference(minimap, "mapDisplay", ref errors);
                CheckReference(minimap, "playerMarker", ref errors);
                CheckReference(minimap, "waypointMarker", ref errors);
                CheckReference(minimap, "routeRenderer", ref errors);
            }
            if (vehicle != null)
            {
                CheckReference(vehicle, "playerRoot", ref errors);
                CheckReference(vehicle, "characterController", ref errors);
                CheckReference(vehicle, "playerController", ref errors);
                CheckReference(vehicle, "vehicleController", ref errors);
                CheckReference(vehicle, "vehicleBody", ref errors);
                CheckReference(vehicle, "driverSeat", ref errors);
                CheckReference(vehicle, "exitPoint", ref errors);
                CheckReference(vehicle, "cameraRig", ref errors);
                CheckReference(vehicle, "onFootFirstPersonTarget", ref errors);
                CheckReference(vehicle, "vehicleCameraTarget", ref errors);
                CheckReference(vehicle, "vehicleFirstPersonTarget", ref errors);
            }
            if (dispatchNavigation != null)
            {
                CheckReference(dispatchNavigation, "dispatch", ref errors);
                CheckReference(dispatchNavigation, "roadGraph", ref errors);
                CheckReference(dispatchNavigation, "minimap", ref errors);
                CheckReference(dispatchNavigation, "player", ref errors);
            }
            if (spawnSeeder != null)
            {
                CheckReference(spawnSeeder, "roadGraph", ref errors);
                CheckReference(spawnSeeder, "dispatch", ref errors);
            }
            if (trunk != null)
            {
                CheckReference(trunk, "player", ref errors);
                CheckReference(trunk, "trunkInteractionPoint", ref errors);
                CheckReference(trunk, "hatch", ref errors);
                CheckReference(trunk, "handSocket", ref errors);
                CheckReference(trunk, "placementOrigin", ref errors);
            }
            if (trunkHud != null)
            {
                CheckReference(trunkHud, "player", ref errors);
                CheckReference(trunkHud, "trunk", ref errors);
                CheckReference(trunkHud, "extinguisher", ref errors);
            }
            if (detaineeTransportHud != null)
            {
                CheckReference(detaineeTransportHud, "player", ref errors);
                CheckReference(detaineeTransportHud, "roadGraph", ref errors);
                CheckReference(detaineeTransportHud, "minimap", ref errors);
            }
            if (roadblockHud != null) CheckReference(roadblockHud, "player", ref errors);
            if (vehicleInput != null)
            {
                CheckReference(vehicleInput, "interaction", ref errors);
                CheckReference(vehicleInput, "vehicle", ref errors);
                CheckReference(vehicleInput, "enterButton", ref errors);
                CheckReference(vehicleInput, "exitButton", ref errors);
                CheckReference(vehicleInput, "cameraModeButton", ref errors);
                CheckReference(vehicleInput, "cameraRig", ref errors);
            }
            if (trafficStopHud != null)
            {
                CheckReference(trafficStopHud, "player", ref errors);
                CheckReference(trafficStopHud, "panel", ref errors);
                CheckReference(trafficStopHud, "heading", ref errors);
                CheckReference(trafficStopHud, "details", ref errors);
                CheckReference(trafficStopHud, "status", ref errors);
                CheckReference(trafficStopHud, "actionButton", ref errors);
                CheckReference(trafficStopHud, "warningButton", ref errors);
                CheckReference(trafficStopHud, "citationButton", ref errors);
                CheckReference(trafficStopHud, "investigationButton", ref errors);
                CheckReference(trafficStopHud, "noActionButton", ref errors);
            }
            if (backupManager != null)
            {
                CheckReference(backupManager, "backupPrefab", ref errors);
                CheckReference(backupManager, "playerTransform", ref errors);
                CheckReference(backupManager, "returnPoint", ref errors);
                CheckArrayReferences(backupManager, "spawnPoints", ref errors);
            }
            if (mdtTerminal != null) CheckReference(mdtTerminal, "database", ref errors);
            if (mdtHud != null)
            {
                CheckReference(mdtHud, "terminal", ref errors);
                CheckReference(mdtHud, "panel", ref errors);
                CheckReference(mdtHud, "searchInput", ref errors);
                CheckReference(mdtHud, "resultText", ref errors);
                CheckReference(mdtHud, "openButton", ref errors);
                CheckReference(mdtHud, "closeButton", ref errors);
                CheckReference(mdtHud, "plateButton", ref errors);
                CheckReference(mdtHud, "licenseButton", ref errors);
                CheckReference(mdtHud, "nameButton", ref errors);
            }
            if (suspectHud != null)
            {
                CheckReference(suspectHud, "player", ref errors);
                CheckReference(suspectHud, "commands", ref errors);
                CheckReference(suspectHud, "panel", ref errors);
                CheckReference(suspectHud, "heading", ref errors);
                CheckReference(suspectHud, "status", ref errors);
                CheckReference(suspectHud, "showHandsButton", ref errors);
                CheckReference(suspectHud, "turnAroundButton", ref errors);
                CheckReference(suspectHud, "kneelButton", ref errors);
                CheckReference(suspectHud, "detainButton", ref errors);
                CheckReference(suspectHud, "followButton", ref errors);
                CheckReference(suspectHud, "stayButton", ref errors);
                CheckReference(suspectHud, "releaseButton", ref errors);
            }
            if (backupHud != null)
            {
                CheckReference(backupHud, "backup", ref errors);
                CheckReference(backupHud, "player", ref errors);
                CheckReference(backupHud, "status", ref errors);
                CheckReference(backupHud, "toggleButton", ref errors);
                CheckReference(backupHud, "requestButton", ref errors);
                CheckReference(backupHud, "followButton", ref errors);
                CheckReference(backupHud, "holdButton", ref errors);
                CheckReference(backupHud, "standDownButton", ref errors);
            }
            if (policeAirSupport != null)
            {
                CheckReference(policeAirSupport, "requestButton", ref errors);
                CheckReference(policeAirSupport, "statusText", ref errors);
            }
            if (towHud != null)
            {
                CheckReference(towHud, "player", ref errors);
                CheckReference(towHud, "panel", ref errors);
                CheckReference(towHud, "heading", ref errors);
                CheckReference(towHud, "details", ref errors);
                CheckReference(towHud, "status", ref errors);
                CheckReference(towHud, "requestButton", ref errors);
            }
            if (pursuitHud != null)
            {
                CheckReference(pursuitHud, "panel", ref errors);
                CheckReference(pursuitHud, "heading", ref errors);
                CheckReference(pursuitHud, "details", ref errors);
                CheckReference(pursuitHud, "status", ref errors);
                CheckReference(pursuitHud, "terminateButton", ref errors);
                CheckReference(pursuitHud, "airSupportButton", ref errors);
            }
            if (trafficSpawner != null)
            {
                CheckReference(trafficSpawner, "routeBuilder", ref errors);
                CheckReference(trafficSpawner, "vehiclePrefab", ref errors);
                CheckReference(trafficSpawner, "roadGraph", ref errors);
            }

            if (dispatchHud != null)
            {
                CheckReference(dispatchHud, "dispatch", ref errors);
                CheckReference(dispatchHud, "navigation", ref errors);
                CheckReference(dispatchHud, "player", ref errors);
                CheckReference(dispatchHud, "panel", ref errors);
                CheckReference(dispatchHud, "acceptButton", ref errors);
                CheckReference(dispatchHud, "declineButton", ref errors);
                CheckReference(dispatchHud, "onSceneButton", ref errors);
                CheckReference(dispatchHud, "resolveButton", ref errors);
            }

            var officerAnimator = player != null ? player.GetComponent<Animator>() : null;
            if (officerAnimator == null && player != null)
                officerAnimator = player.GetComponentInChildren<Animator>(true);
            if (officerAnimator != null)
            {
                ValidateHumanoidAnimator(officerAnimator, player.gameObject.name, ref errors);
                Check(player.GetComponent<MetroPolice.Characters.HumanoidAnimationDriver>() != null,
                    "Player HumanoidAnimationDriver exists", ref errors);
            }
            else
            {
                warnings++;
                Debug.LogWarning("[METRO POLICE] No officer Animator found; capsule fallback is active. Import generated character FBX assets to enable the rigged player.");
            }

            ValidateCharacterPrefab("Assets/Generated/Prefabs/Officer_Proxy.prefab", ref errors, ref warnings);
            ValidateCharacterPrefab("Assets/Generated/Prefabs/Civilian_Proxy.prefab", ref errors, ref warnings);
            ValidateCharacterPrefab("Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab", ref errors, ref warnings);
            ValidateCharacterPrefab("Assets/Generated/Prefabs/Driver_Proxy.prefab", ref errors, ref warnings);
            ValidateCharacterPrefab("Assets/Generated/Prefabs/Suspect_Proxy.prefab", ref errors, ref warnings);

            int actionButtons = Object.FindObjectsByType<MobileActionButton>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Check(actionButtons >= 8, "Mobile action buttons are present (" + actionButtons + ")", ref errors);

            string summary = "[METRO POLICE] Scene validation finished. Errors: " + errors +
                ", warnings: " + warnings + ".";
            if (errors == 0) Debug.Log(summary);
            else Debug.LogError(summary);
        }

        private static void ValidateCharacterPrefab(string path, ref int errors, ref int warnings)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                warnings++;
                Debug.LogWarning("[METRO POLICE] Character prefab is missing: " + path);
                return;
            }

            var animator = prefab.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                errors++;
                Debug.LogError("[METRO POLICE] Character prefab has no Animator: " + path);
                return;
            }

            ValidateHumanoidAnimator(animator, path, ref errors);
            Check(prefab.GetComponent<MetroPolice.Characters.HumanoidAnimationDriver>() != null,
                path + " has HumanoidAnimationDriver", ref errors);
        }

        private static void ValidateHumanoidAnimator(Animator animator, string label, ref int errors)
        {
            Check(animator.avatar != null, label + " has Avatar", ref errors);
            if (animator.avatar != null)
            {
                Check(animator.avatar.isValid && animator.avatar.isHuman,
                    label + " Avatar is valid Humanoid", ref errors);
                HumanBodyBones[] requiredBones =
                {
                    HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest,
                    HumanBodyBones.Head, HumanBodyBones.LeftUpperArm,
                    HumanBodyBones.RightUpperArm, HumanBodyBones.LeftHand,
                    HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg,
                    HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftFoot,
                    HumanBodyBones.RightFoot
                };
                foreach (HumanBodyBones bone in requiredBones)
                    Check(animator.avatar.GetBoneTransform(bone) != null,
                        label + " maps " + bone, ref errors);
            }
            Check(animator.runtimeAnimatorController != null,
                label + " has Animator Controller", ref errors);
        }

        private static void CheckReference(Object target, string propertyName, ref int errors)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null || property.propertyType != SerializedPropertyType.ObjectReference ||
                property.objectReferenceValue == null)
            {
                errors++;
                Debug.LogError("[METRO POLICE] Missing serialized reference '" + propertyName +
                    "' on " + target.GetType().Name + ".", target);
            }
        }

        private static void CheckArrayReferences(Object target, string propertyName, ref int errors)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray || property.arraySize == 0)
            {
                errors++;
                Debug.LogError("[METRO POLICE] Missing or empty reference array '" +
                    propertyName + "' on " + target.GetType().Name + ".", target);
                return;
            }
            for (int i = 0; i < property.arraySize; i++)
            {
                if (property.GetArrayElementAtIndex(i).objectReferenceValue != null) continue;
                errors++;
                Debug.LogError("[METRO POLICE] Missing reference '" + propertyName +
                    "[" + i + "]' on " + target.GetType().Name + ".", target);
            }
        }

        private static void Check(bool passed, string description, ref int errors)
        {
            if (passed) return;
            errors++;
            Debug.LogError("[METRO POLICE] Validation failed: " + description);
        }
    }
}
#endif
