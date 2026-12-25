#if UNITY_EDITOR
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// Builds and verifies the walkable navigation mesh for the active prototype scene.
    /// Collects static scene colliders only; moving actors are not used as bake geometry.
    /// </summary>
    public static class MetroPoliceNavigationMeshBuilder
    {
        [MenuItem("METRO POLICE/World/Build Navigation Mesh")]
        public static void BuildActiveScene()
        {
            BuildForScene(SceneManager.GetActiveScene());
        }

        public static bool BuildForScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[METRO POLICE] Cannot bake NavMesh: active scene is not loaded.");
                return false;
            }

            NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
            if (surface == null)
            {
                var root = new GameObject("WorldNavigationMesh");
                SceneManager.MoveGameObjectToScene(root, scene);
                surface = root.AddComponent<NavMeshSurface>();
            }

            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~0;
            surface.ignoreNavMeshAgent = true;
            surface.ignoreNavMeshObstacle = true;
            surface.overrideTileSize = true;
            surface.tileSize = 128;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.20f;
            surface.minRegionArea = 2f;

            try
            {
                surface.BuildNavMesh();
                var triangulation = NavMesh.CalculateTriangulation();
                if (triangulation.vertices == null || triangulation.vertices.Length < 3)
                {
                    Debug.LogError("[METRO POLICE] NavMesh bake completed without walkable triangles. Check ground and collider layers.");
                    return false;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("[METRO POLICE] NavMesh bake passed: " +
                    triangulation.vertices.Length + " vertices, " +
                    triangulation.indices.Length / 3 + " triangles. Check officer, suspect and backup reachability in Play Mode.");
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[METRO POLICE] NavMesh bake failed: " + exception);
                return false;
            }
        }

        [MenuItem("METRO POLICE/World/Validate Navigation Mesh")]
        public static void ValidateActiveScene()
        {
            var surface = Object.FindFirstObjectByType<NavMeshSurface>();
            var triangulation = NavMesh.CalculateTriangulation();
            if (surface == null || triangulation.vertices == null || triangulation.vertices.Length < 3)
            {
                Debug.LogError("[METRO POLICE] Navigation mesh validation failed: missing surface or no walkable triangles.");
                return;
            }

            int reachableSamples = 0;
            Vector3[] samples =
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(-120f, 0f, -80f),
                new Vector3(120f, 0f, 80f),
                new Vector3(-300f, 0f, 180f),
                new Vector3(300f, 0f, -180f)
            };
            foreach (Vector3 sample in samples)
                if (NavMesh.SamplePosition(sample, out NavMeshHit hit, 30f, NavMesh.AllAreas))
                    reachableSamples++;

            if (reachableSamples == 0)
                Debug.LogError("[METRO POLICE] NavMesh contains triangles but none of the district test points are reachable.");
            else
                Debug.Log("[METRO POLICE] NavMesh structural validation passed. Reachable district samples: " +
                    reachableSamples + "/5. Run Play Mode tests for suspect/backup paths.");
        }
    }
}
#endif
