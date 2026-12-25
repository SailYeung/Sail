#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// Copies the generated Blender road graph into Unity's generated asset folder
    /// so the prototype scene builder can assign it automatically.
    /// </summary>
    public static class MetroPoliceRoadNetworkImporter
    {
        private const string SourcePath = "Tools/Blender/Generated/RoadNetwork.json";
        private const string DestinationFolder = "Assets/Generated";
        private const string DestinationPath = DestinationFolder + "/RoadNetwork.json";

        [MenuItem("METRO POLICE/Import Generated Road Network")]
        public static void ImportRoadNetwork()
        {
            if (!File.Exists(SourcePath))
            {
                EditorUtility.DisplayDialog("METRO POLICE",
                    "RoadNetwork.json was not found. Extract the Blender artifact so the file exists at:\n" +
                    SourcePath, "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder(DestinationFolder))
            {
                if (!AssetDatabase.IsValidFolder("Assets"))
                    return;
                AssetDatabase.CreateFolder("Assets", "Generated");
            }

            File.Copy(SourcePath, DestinationPath, true);
            AssetDatabase.ImportAsset(DestinationPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();

            TextAsset imported = AssetDatabase.LoadAssetAtPath<TextAsset>(DestinationPath);
            if (imported == null)
            {
                EditorUtility.DisplayDialog("METRO POLICE",
                    "The road graph file was copied but Unity could not import it as a TextAsset.",
                    "OK");
                return;
            }

            EditorUtility.DisplayDialog("METRO POLICE",
                "Road network imported. Rebuild the prototype scene to assign the lane-aware graph.",
                "OK");
            Debug.Log("[METRO POLICE] Imported lane-aware road graph: " + DestinationPath);
        }
    }
}
#endif
