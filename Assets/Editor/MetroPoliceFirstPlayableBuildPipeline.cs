#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// Single entry point for generated assets, character rigs, district scenes,
    /// prototype scene creation and pre-Play-Mode validation.
    /// </summary>
    public static class MetroPoliceFirstPlayableBuildPipeline
    {
        [MenuItem("METRO POLICE/Build First Playable World (All Steps)")]
        public static void BuildFirstPlayableWorld()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] requiredFiles =
            {
                "Assets/Generated/MetroCity_Blockout.fbx",
                "Assets/Generated/RoadNetwork.json",
                "Assets/Generated/Officer_Proxy.fbx",
                "Assets/Generated/Civilian_Proxy.fbx",
                "Assets/Generated/Civilian_Alt_Proxy.fbx",
                "Assets/Generated/Driver_Proxy.fbx",
                "Assets/Generated/Suspect_Proxy.fbx"
            };

            foreach (string path in requiredFiles)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(path) == null)
                {
                    Debug.LogError("[METRO POLICE] Build stopped. Missing generated source asset: " +
                        path + ". Copy the latest Blender workflow artifact into Assets/Generated.");
                    return;
                }
            }

            const string districtFolder = "Assets/Generated/Districts";
            string[] districtModels = AssetDatabase.FindAssets("t:Model", new[] { districtFolder });
            if (districtModels.Length != 9)
            {
                Debug.LogError("[METRO POLICE] Build stopped. Expected 9 district FBX models in " +
                    districtFolder + ", found " + districtModels.Length + ".");
                return;
            }

            // Import every generated FBX and create the district/character prefabs
            // before downstream builders attempt to load those prefab assets.
            MetroPoliceGeneratedModelImporter.ImportAndCreatePrefabs();

            MetroPoliceCharacterAssetPipeline.BuildAll();
            if (!AllCharacterPrefabsExist())
            {
                Debug.LogError("[METRO POLICE] First playable build stopped: one or more Humanoid character prefabs were not generated.");
                return;
            }

            if (!MetroPoliceDistrictSceneBuilder.BuildDistrictScenesForFirstPlayableBuild())
            {
                Debug.LogError("[METRO POLICE] First playable build stopped: all nine district scenes must be freshly generated, saved and NavMesh-baked successfully.");
                return;
            }
            if (!AllDistrictScenesExist())
            {
                Debug.LogError("[METRO POLICE] First playable build stopped: all nine additive district scenes must be generated before creating the playable world.");
                return;
            }

            MetroPolicePrototypeSceneBuilder.BuildScene();
            EnsurePrototypeIsStartupScene();
            MetroPolicePrototypeSceneValidator.ValidateActiveScene();
            MetroPoliceCharacterAssetPipeline.ValidateCharacters();
            MetroPoliceCharacterAssetPipeline.ValidateAnimationClips();
            MetroPoliceNavigationMeshBuilder.ValidateActiveScene();
            MetroPoliceDistrictSceneBuilder.ValidateDistrictSceneSetup();

            Debug.Log("[METRO POLICE] First playable world build sequence finished. Review all validation errors and warnings, then enter Play Mode for movement, suspect, backup, vehicle and traffic integration tests.");
        }

        private static bool AllCharacterPrefabsExist()
        {
            string[] prefabs =
            {
                "Assets/Generated/Prefabs/Officer_Proxy.prefab",
                "Assets/Generated/Prefabs/Civilian_Proxy.prefab",
                "Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab",
                "Assets/Generated/Prefabs/Driver_Proxy.prefab",
                "Assets/Generated/Prefabs/Suspect_Proxy.prefab"
            };

            foreach (string path in prefabs)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                    return false;
            return true;
        }

        private static bool AllDistrictScenesExist()
        {
            for (int x = 0; x < 3; x++)
            for (int z = 0; z < 3; z++)
            {
                string path = "Assets/Scenes/World/District_" + x + "_" + z + ".unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    return false;
            }
            return true;
        }

        private static void EnsurePrototypeIsStartupScene()
        {
            const string prototypePath = "Assets/Scenes/MetroPolice_Prototype.unity";
            var ordered = new List<EditorBuildSettingsScene>();
            bool foundPrototype = false;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == prototypePath)
                {
                    ordered.Insert(0, new EditorBuildSettingsScene(prototypePath, true));
                    foundPrototype = true;
                }
                else
                {
                    ordered.Add(scene);
                }
            }

            if (!foundPrototype)
            {
                Debug.LogError("[METRO POLICE] Prototype scene is missing from Build Settings; Android startup cannot be guaranteed.");
                return;
            }

            EditorBuildSettings.scenes = ordered.ToArray();
            Debug.Log("[METRO POLICE] Startup scene order verified: MetroPolice_Prototype is first; district scenes remain available for additive loading.");
        }
    }
}
#endif
