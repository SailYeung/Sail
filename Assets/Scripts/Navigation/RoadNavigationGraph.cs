using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Navigation
{
    /// <summary>
    /// Lightweight waypoint graph for road-based navigation.
    /// Place nodes at road junctions and connect adjacent junctions in the Inspector.
    /// Distances are measured in Unity world units (1 unit = 1 metre).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoadNavigationGraph : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Node
        {
            public Transform point;
            public List<int> connections = new List<int>();
        }

        [SerializeField] private List<Node> nodes = new List<Node>();
        [Header("Generated road network")]
        [SerializeField] private TextAsset roadNetworkJson;
        [SerializeField, Min(1f)] private float maximumSnapDistance = 80f;

        [System.Serializable]
        private sealed class RoadNetworkData { public RoadNodeData[] nodes; }
        [System.Serializable]
        private sealed class RoadNodeData
        {
            public float x;
            public float z;
            public int[] connections;
        }

        private Transform generatedRoot;

        private void Awake()
        {
            if (roadNetworkJson != null) LoadGeneratedNetwork(roadNetworkJson);
        }

        public bool LoadGeneratedNetwork(TextAsset source)
        {
            if (source == null) return false;
            RoadNetworkData data;
            try { data = JsonUtility.FromJson<RoadNetworkData>(source.text); }
            catch (System.Exception exception)
            {
                Debug.LogError("RoadNavigationGraph: Invalid road network JSON: " + exception.Message);
                return false;
            }
            if (data == null || data.nodes == null || data.nodes.Length == 0)
            {
                Debug.LogError("RoadNavigationGraph: Road network contains no nodes.");
                return false;
            }
            if (generatedRoot != null) Destroy(generatedRoot.gameObject);
            generatedRoot = new GameObject("Generated Road Waypoints").transform;
            generatedRoot.SetParent(transform, false);
            nodes.Clear();
            for (int i = 0; i < data.nodes.Length; i++)
            {
                RoadNodeData sourceNode = data.nodes[i];
                GameObject point = new GameObject("RoadNode_" + i.ToString("D4"));
                point.transform.SetParent(generatedRoot, false);
                point.transform.localPosition = new Vector3(sourceNode.x, 0f, sourceNode.z);
                nodes.Add(new Node { point = point.transform });
            }
            for (int i = 0; i < data.nodes.Length; i++)
            {
                int[] links = data.nodes[i].connections;
                if (links == null) continue;
                for (int j = 0; j < links.Length; j++)
                    if (links[j] >= 0 && links[j] < nodes.Count && links[j] != i)
                        nodes[i].connections.Add(links[j]);
            }
            return true;
        }

        public bool TryFindRoute(Vector3 start, Vector3 destination, List<Vector3> result)
        {
            if (result == null) return false;
            result.Clear();
            if (nodes == null || nodes.Count == 0) return false;

            int startIndex = FindNearestNode(start);
            int endIndex = FindNearestNode(destination);
            if (startIndex < 0 || endIndex < 0) return false;
            if (Vector3.Distance(start, nodes[startIndex].point.position) > maximumSnapDistance ||
                Vector3.Distance(destination, nodes[endIndex].point.position) > maximumSnapDistance)
                return false;

            int count = nodes.Count;
            float[] costs = new float[count];
            int[] previous = new int[count];
            bool[] visited = new bool[count];
            for (int i = 0; i < count; i++)
            {
                costs[i] = float.PositiveInfinity;
                previous[i] = -1;
            }
            costs[startIndex] = 0f;

            for (int step = 0; step < count; step++)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    if (!visited[i] && costs[i] < best)
                    {
                        best = costs[i];
                        current = i;
                    }
                }

                if (current < 0) break;
                if (current == endIndex) break;
                visited[current] = true;

                Node node = nodes[current];
                if (node == null || node.point == null || node.connections == null) continue;
                for (int c = 0; c < node.connections.Count; c++)
                {
                    int neighbour = node.connections[c];
                    if (neighbour < 0 || neighbour >= count || neighbour == current || visited[neighbour]) continue;
                    Node next = nodes[neighbour];
                    if (next == null || next.point == null) continue;

                    float candidate = costs[current] +
                        Vector3.Distance(node.point.position, next.point.position);
                    if (candidate < costs[neighbour])
                    {
                        costs[neighbour] = candidate;
                        previous[neighbour] = current;
                    }
                }
            }

            if (startIndex != endIndex && previous[endIndex] < 0) return false;

            List<int> reversed = new List<int>();
            int cursor = endIndex;
            reversed.Add(cursor);
            while (cursor != startIndex)
            {
                cursor = previous[cursor];
                if (cursor < 0) return false;
                reversed.Add(cursor);
            }

            result.Add(start);
            for (int i = reversed.Count - 1; i >= 0; i--)
            {
                Transform point = nodes[reversed[i]].point;
                if (point != null) result.Add(point.position);
            }
            result.Add(destination);
            return true;
        }


        public bool TryFindRouteAvoidingClosures(Vector3 start, Vector3 destination, List<Vector3> result)
        {
            if (result == null) return false;
            result.Clear();
            if (nodes == null || nodes.Count == 0) return false;
            int startIndex = FindNearestNode(start);
            int endIndex = FindNearestNode(destination);
            if (startIndex < 0 || endIndex < 0) return false;
            if (Vector3.Distance(start, nodes[startIndex].point.position) > maximumSnapDistance ||
                Vector3.Distance(destination, nodes[endIndex].point.position) > maximumSnapDistance)
                return false;

            var closures = MetroPolice.Traffic.RoadClosureBarrier.ActiveBarriers;
            int count = nodes.Count;
            float[] costs = new float[count];
            int[] previous = new int[count];
            bool[] visited = new bool[count];
            for (int i = 0; i < count; i++) { costs[i] = float.PositiveInfinity; previous[i] = -1; }
            costs[startIndex] = 0f;

            for (int step = 0; step < count; step++)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                    if (!visited[i] && costs[i] < best) { best = costs[i]; current = i; }
                if (current < 0 || current == endIndex) break;
                visited[current] = true;
                Node node = nodes[current];
                if (node == null || node.point == null || node.connections == null) continue;

                for (int c = 0; c < node.connections.Count; c++)
                {
                    int neighbour = node.connections[c];
                    if (neighbour < 0 || neighbour >= count || neighbour == current || visited[neighbour]) continue;
                    Node next = nodes[neighbour];
                    if (next == null || next.point == null ||
                        EdgeIntersectsClosure(node.point.position, next.point.position, closures)) continue;
                    float candidate = costs[current] + Vector3.Distance(node.point.position, next.point.position);
                    if (candidate < costs[neighbour]) { costs[neighbour] = candidate; previous[neighbour] = current; }
                }
            }

            if (startIndex != endIndex && previous[endIndex] < 0) return false;
            List<int> reversed = new List<int>();
            int cursor = endIndex;
            reversed.Add(cursor);
            while (cursor != startIndex)
            {
                cursor = previous[cursor];
                if (cursor < 0) return false;
                reversed.Add(cursor);
            }
            result.Add(start);
            for (int i = reversed.Count - 1; i >= 0; i--)
                result.Add(nodes[reversed[i]].point.position);
            result.Add(destination);
            return true;
        }

        private static bool EdgeIntersectsClosure(Vector3 a, Vector3 b,
            IReadOnlyList<MetroPolice.Traffic.RoadClosureBarrier> closures)
        {
            for (int i = 0; i < closures.Count; i++)
            {
                var closure = closures[i];
                if (closure == null || !closure.isActiveAndEnabled) continue;
                Vector3 segment = b - a;
                float lengthSquared = segment.sqrMagnitude;
                float t = lengthSquared > 0.001f
                    ? Mathf.Clamp01(Vector3.Dot(closure.transform.position - a, segment) / lengthSquared) : 0f;
                Vector3 offset = a + segment * t - closure.transform.position;
                offset.y = 0f;
                if (offset.magnitude <= closure.TrafficDetectionRadius + 5f) return true;
            }
            return false;
        }

        public int NodeCount => nodes == null ? 0 : nodes.Count;

        public bool TryGetNodePosition(int index, out Vector3 position)
        {
            position = Vector3.zero;
            if (nodes == null || index < 0 || index >= nodes.Count ||
                nodes[index] == null || nodes[index].point == null) return false;
            position = nodes[index].point.position;
            return true;
        }

        public List<int> GetNodeConnections(int index)
        {
            if (nodes == null || index < 0 || index >= nodes.Count || nodes[index] == null)
                return new List<int>();
            return nodes[index].connections == null
                ? new List<int>() : new List<int>(nodes[index].connections);
        }

        private int FindNearestNode(Vector3 position)
        {
            int nearest = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] == null || nodes[i].point == null) continue;
                float distance = (nodes[i].point.position - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearest = i;
                }
            }
            return nearest;
        }
    }
}