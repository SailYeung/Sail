#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// Converts the nine imported district FBX prefabs into additive Unity scenes.
    /// District geometry keeps its authored world-space coordinates; do not offset
    /// the prefab roots or adjacent sectors will no longer meet at their boundaries.
    /// </summary>
    public static class MetroPoliceDistrictSceneBuilder
    {
        private const string PrefabFolder = "Assets/Generated/Prefabs";
        private const string SceneFolder = "Assets/Scenes/World";

        [MenuItem("METRO POLICE/Build Additive District Scenes")]
        public static void BuildDistrictScenes()
        {
            BuildDistrictScenesInternal();
        }

        public static bool BuildDistrictScenesForFirstPlayableBuild()
        {
            return BuildDistrictScenesInternal();
        }

        private static bool BuildDistrictScenesInternal()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder(SceneFolder);

            var generatedPaths = new List<string>();
            int created = 0;
            int missing = 0;
            int navMeshFailures = 0;
            int generationFailures = 0;

            for (int x = 0; x < 3; x++)
            for (int z = 0; z < 3; z++)
            {
                string districtName = "District_" + x + "_" + z;
                string prefabPath = PrefabFolder + "/" + districtName + ".prefab";
                string scenePath = SceneFolder + "/" + districtName + ".unity";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning("[METRO POLICE] Missing " + prefabPath +
                        ". Run Import Generated FBX Assets & Create Prefabs first.");
                    missing++;
                    continue;
                }

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                if (instance == null)
                {
                    Debug.LogError("[METRO POLICE] Failed to instantiate " + prefabPath);
                    EditorSceneManager.CloseScene(scene, true);
                    generationFailures++;
                    continue;
                }

                instance.name = "DistrictGeometry_" + x + "_" + z;
                // District FBX objects already carry global X/Z positions.
                // Keep the root at identity so neighboring scenes share exact coordinates.
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale = Vector3.one;

                // Each additive district owns its NavMeshData so streamed-in
                // sectors contribute walkable surfaces when loaded at runtime.
                if (!MetroPoliceNavigationMeshBuilder.BuildForScene(scene))
                    navMeshFailures++;

                EditorSceneManager.MarkSceneDirty(scene);
                if (EditorSceneManager.SaveScene(scene, scenePath))
                {
                    generatedPaths.Add(scenePath);
                    created++;
                }
                else
                {
                    generationFailures++;
                    Debug.LogError("[METRO POLICE] Failed to save generated district scene: " + scenePath);
                }
                EditorSceneManager.CloseScene(scene, true);
            }

            AddScenesToBuildSettings(generatedPaths);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            bool success = created == 9 && missing == 0 &&
                generationFailures == 0 && navMeshFailures == 0;
            string summary = "[METRO POLICE] District scene generation finished. Created: " +
                created + "/9, missing prefabs: " + missing +
                ", scene generation/save failures: " + generationFailures +
                ", district NavMesh bake failures: " + navMeshFailures +
                ". Each saved district owns its own NavMeshData for additive loading.";
            if (success) Debug.Log(summary);
            else Debug.LogError(summary + " First playable build must stop.");
            return success;
        }

        [MenuItem("METRO POLICE/Validate District Scene Setup")]
        public static void ValidateDistrictSceneSetup()
        {
            var buildScenes = new HashSet<string>();
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled) buildScenes.Add(scene.path);

            int errors = 0;
            for (int x = 0; x < 3; x++)
            for (int z = 0; z < 3; z++)
            {
                string districtName = "District_" + x + "_" + z;
                string prefabPath = PrefabFolder + "/" + districtName + ".prefab";
                string scenePath = SceneFolder + "/" + districtName + ".unity";

                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                {
                    Debug.LogError("[METRO POLICE] Missing district prefab: " + prefabPath);
                    errors++;
                }

                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                {
                    Debug.LogError("[METRO POLICE] Missing district scene: " + scenePath);
                    errors++;
                }
                else
                {
                    if (!buildScenes.Contains(scenePath))
                    {
                        Debug.LogError("[METRO POLICE] District scene is not enabled in Build Settings: " + scenePath);
                        errors++;
                    }

                    Scene districtScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                    bool hasBakedNavMesh = false;
                    if (districtScene.IsValid() && districtScene.isLoaded)
                    {
                        foreach (GameObject root in districtScene.GetRootGameObjects())
                        {
                            var surface = root.GetComponentInChildren<Unity.AI.Navigation.NavMeshSurface>(true);
                            if (surface != null && surface.navMeshData != null)
                            {
                                hasBakedNavMesh = true;
                                break;
                            }
                        }
                        EditorSceneManager.CloseScene(districtScene, true);
                    }

                    if (!hasBakedNavMesh)
                    {
                        Debug.LogError("[METRO POLICE] District scene has no baked NavMeshData: " + scenePath);
                        errors++;
                    }
                }
            }

            string summary = "[METRO POLICE] District validation finished. Errors: " +
                errors + ". This checks asset/build registration only; inspect visual seams in Scene view.";
            if (errors == 0) Debug.Log(summary);
            else Debug.LogError(summary);
        }

        private static void AddScenesToBuildSettings(List<string> newPaths)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var known = new HashSet<string>();
            foreach (var scene in scenes) known.Add(scene.path);

            foreach (string path in newPaths)
            {
                if (known.Add(path))
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
