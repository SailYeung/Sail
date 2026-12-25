#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// Applies Unity-native FBX import settings and creates reusable prefabs
    /// from the generated Blender blockout assets copied into Assets/Generated.
    /// </summary>
    public sealed class MetroPoliceGeneratedModelImporter : AssetPostprocessor
    {
        private const string GeneratedRoot = "Assets/Generated/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(GeneratedRoot) ||
                !string.Equals(Path.GetExtension(assetPath), ".fbx", System.StringComparison.OrdinalIgnoreCase))
                return;

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importMaterials = true;
            importer.meshCompression = ModelImporterMeshCompression.Medium;

            string modelName = Path.GetFileNameWithoutExtension(assetPath);
            if (modelName == "Officer_Proxy" || modelName == "Civilian_Proxy" ||
                modelName == "Civilian_Alt_Proxy" || modelName == "Driver_Proxy" ||
                modelName == "Suspect_Proxy")
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                importer.optimizeGameObjects = false;
                importer.importVisibility = false;
                importer.importCameras = false;
                importer.importLights = false;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                // Static MeshColliders need readable source meshes for reliable cooking.
                importer.isReadable = true;
            }
        }

        [MenuItem("METRO POLICE/Import Generated FBX Assets & Create Prefabs")]
        public static void ImportAndCreatePrefabs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated"))
                AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder("Assets/Generated/Prefabs"))
                AssetDatabase.CreateFolder("Assets/Generated", "Prefabs");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            CreatePrefab("Assets/Generated/MetroCity_Blockout.fbx",
                "Assets/Generated/Prefabs/MetroCity_Blockout.prefab", true);
            CreatePrefab("Assets/Generated/Officer_Proxy.fbx",
                "Assets/Generated/Prefabs/Officer_Proxy.prefab", false);
            CreatePrefab("Assets/Generated/Civilian_Proxy.fbx",
                "Assets/Generated/Prefabs/Civilian_Proxy.prefab", false);
            CreatePrefab("Assets/Generated/Civilian_Alt_Proxy.fbx",
                "Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab", false);
            CreatePrefab("Assets/Generated/Driver_Proxy.fbx",
                "Assets/Generated/Prefabs/Driver_Proxy.prefab", false);
            CreatePrefab("Assets/Generated/Suspect_Proxy.fbx",
                "Assets/Generated/Prefabs/Suspect_Proxy.prefab", false);

            const string districtFolder = "Assets/Generated/Districts";
            if (AssetDatabase.IsValidFolder(districtFolder))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { districtFolder }))
                {
                    string modelPath = AssetDatabase.GUIDToAssetPath(guid);
                    string prefabPath = "Assets/Generated/Prefabs/" +
                        Path.GetFileNameWithoutExtension(modelPath) + ".prefab";
                    CreatePrefab(modelPath, prefabPath, true);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[METRO POLICE] FBX import complete. City, all five character-role and available district prefabs were created.");
        }

        private static void CreatePrefab(string modelPath, string prefabPath, bool addStaticMeshColliders)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                Debug.LogWarning("[METRO POLICE] Missing generated model: " + modelPath +
                    ". Copy the Blender artifact into Assets/Generated first.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (instance == null) return;

            if (addStaticMeshColliders)
            {
                foreach (var meshFilter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (meshFilter.sharedMesh == null || meshFilter.GetComponent<Collider>() != null)
                        continue;

                    var meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
                    meshCollider.sharedMesh = meshFilter.sharedMesh;
                    meshCollider.convex = false;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
        }
    }
}
#endif
