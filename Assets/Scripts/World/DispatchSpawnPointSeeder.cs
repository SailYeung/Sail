using UnityEngine;
using MetroPolice.Dispatch;
using MetroPolice.Navigation;

namespace MetroPolice.World
{
    /// <summary>Seeds callout locations from the generated road graph after it loads at scene start.</summary>
    [DisallowMultipleComponent]
    public sealed class DispatchSpawnPointSeeder : MonoBehaviour
    {
        [SerializeField] private RoadNavigationGraph roadGraph;
        [SerializeField] private DispatchSystem dispatch;
        [SerializeField, Min(4)] private int desiredSpawnPoints = 12;

        private void Start()
        {
            if (roadGraph == null || dispatch == null || roadGraph.NodeCount == 0) return;
            int count = Mathf.Min(desiredSpawnPoints, roadGraph.NodeCount);
            var points = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                int node = Mathf.RoundToInt((roadGraph.NodeCount - 1) * (i / (float)count));
                if (!roadGraph.TryGetNodePosition(node, out Vector3 position)) continue;
                var anchor = new GameObject("Metro City Sector " + (i + 1).ToString("D2"));
                anchor.transform.SetParent(transform, false);
                anchor.transform.position = position + Vector3.up * 0.15f;
                points[i] = anchor.transform;
            }
            dispatch.SetCalloutSpawnPoints(points);
        }
    }
}
