#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Unity.AI.Navigation;

namespace MetroPolice.EditorTools
{
    public static class MetroPoliceNavMeshBakeUtility
    {
        [MenuItem("METRO POLICE/Build Navigation Mesh")]
        public static void BuildNavigationMesh()
        {
            NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface == null)
            {
                GameObject root = new GameObject("METRO POLICE - Runtime Navigation Surface");
                surface = root.AddComponent<NavMeshSurface>();
            }
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
            surface.layerMask = ~0;
            surface.BuildNavMesh();
            Debug.Log("[METRO POLICE] Navigation mesh bake requested. Inspect the blue NavMesh overlay and agent coverage before Play mode.");
        }

        [MenuItem("METRO POLICE/Validate Navigation Mesh")]
        public static void ValidateNavigationMesh()
        {
            NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface == null)
            {
                Debug.LogError("[METRO POLICE] No NavMeshSurface exists. Run Build Navigation Mesh first.");
                return;
            }
            Debug.Log("[METRO POLICE] NavMeshSurface found. Rebuild it after changing city geometry and verify officer/suspect spawn points are on the baked surface.");
        }
    }
}
#endif