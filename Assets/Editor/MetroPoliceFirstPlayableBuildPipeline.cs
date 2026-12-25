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

            MetroPoliceCharacterAssetPipeline.BuildAll();
            MetroPoliceDistrictSceneBuilder.BuildDistrictScenes();
            MetroPolicePrototypeSceneBuilder.BuildScene();
            EnsurePrototypeIsStartupScene();
            MetroPolicePrototypeSceneValidator.ValidateActiveScene();
            MetroPoliceCharacterAssetPipeline.ValidateCharacters();
            MetroPoliceCharacterAssetPipeline.ValidateAnimationClips();
            MetroPoliceNavigationMeshBuilder.ValidateActiveScene();
            MetroPoliceDistrictSceneBuilder.ValidateDistrictSceneSetup();

            Debug.Log("[METRO POLICE] First playable world build sequence finished. Review all validation errors and warnings, then enter Play Mode for movement, suspect, backup, vehicle and traffic integration tests.");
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
