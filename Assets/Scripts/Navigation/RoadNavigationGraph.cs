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
            public List<float> connectionRoadWidths = new List<float>();
            public List<int> connectionLaneCounts = new List<int>();
            public List<bool> connectionOneWay = new List<bool>();
        }

        [SerializeField] private List<Node> nodes = new List<Node>();
        [Header("Generated road network")]
        [SerializeField] private TextAsset roadNetworkJson;
        [SerializeField, Min(1f)] private float maximumSnapDistance = 80f;
        [Header("Turn restrictions")]
        [SerializeField] private List<TurnRestriction> turnRestrictions = new List<TurnRestriction>();

        [System.Serializable]
        public sealed class TurnRestriction
        {
            public int fromNode;
            public int viaNode;
            public int toNode;
        }

        [System.Serializable]
        private sealed class RoadNetworkData
        {
            public RoadNodeData[] nodes;
            public TurnRestriction[] turnRestrictions;
        }
        [System.Serializable]
        private sealed class RoadNodeData
        {
            public float x;
            public float z;
            public int[] connections;
            public float[] connectionRoadWidths;
            public int[] connectionLaneCounts;
            public bool[] connectionOneWay;
        }

        private Transform generatedRoot;
        private readonly List<TurnRestriction> generatedTurnRestrictions =
            new List<TurnRestriction>();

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
            if (!ValidateRoadNetworkData(data, out string validationError))
            {
                Debug.LogError("RoadNavigationGraph: " + validationError);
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
            generatedTurnRestrictions.Clear();
            if (data.turnRestrictions != null)
            {
                for (int i = 0; i < data.turnRestrictions.Length; i++)
                {
                    TurnRestriction candidate = data.turnRestrictions[i];
                    if (candidate == null) continue;
                    bool duplicate = generatedTurnRestrictions.Exists(existing =>
                        existing.fromNode == candidate.fromNode &&
                        existing.viaNode == candidate.viaNode && existing.toNode == candidate.toNode);
                    if (!duplicate) generatedTurnRestrictions.Add(candidate);
                }
            }
            for (int i = 0; i < data.nodes.Length; i++)
            {
                int[] links = data.nodes[i].connections;
                if (links == null) continue;
                for (int j = 0; j < links.Length; j++)
                    if (links[j] >= 0 && links[j] < nodes.Count && links[j] != i)
                    {
                        nodes[i].connections.Add(links[j]);
                        nodes[i].connectionRoadWidths.Add(
                            data.nodes[i].connectionRoadWidths != null &&
                            j < data.nodes[i].connectionRoadWidths.Length
                                ? Mathf.Max(4f, data.nodes[i].connectionRoadWidths[j]) : 8f);
                        nodes[i].connectionLaneCounts.Add(
                            data.nodes[i].connectionLaneCounts != null &&
                            j < data.nodes[i].connectionLaneCounts.Length
                                ? Mathf.Clamp(data.nodes[i].connectionLaneCounts[j], 1, 4) : 1);
                        nodes[i].connectionOneWay.Add(
                            data.nodes[i].connectionOneWay != null &&
                            j < data.nodes[i].connectionOneWay.Length &&
                            data.nodes[i].connectionOneWay[j]);
                    }
            }
            return true;
        }

        private static bool ValidateRoadNetworkData(RoadNetworkData data, out string error)
        {
            error = null;
            if (data == null || data.nodes == null || data.nodes.Length == 0)
            {
                error = "Road network contains no nodes.";
                return false;
            }

            for (int i = 0; i < data.nodes.Length; i++)
            {
                RoadNodeData node = data.nodes[i];
                if (node == null || float.IsNaN(node.x) || float.IsInfinity(node.x) ||
                    float.IsNaN(node.z) || float.IsInfinity(node.z))
                {
                    error = "Road node " + i + " has invalid coordinates or is missing.";
                    return false;
                }

                int[] links = node.connections ?? System.Array.Empty<int>();
                var uniqueLinks = new HashSet<int>();
                for (int j = 0; j < links.Length; j++)
                {
                    int target = links[j];
                    if (target < 0 || target >= data.nodes.Length || target == i ||
                        !uniqueLinks.Add(target))
                    {
                        error = "Road node " + i + " contains an invalid or duplicate connection.";
                        return false;
                    }
                }

                bool hasWidths = node.connectionRoadWidths != null;
                bool hasLanes = node.connectionLaneCounts != null;
                bool hasDirections = node.connectionOneWay != null;
                if (hasWidths || hasLanes || hasDirections)
                {
                    if (!hasWidths || !hasLanes || !hasDirections ||
                        node.connectionRoadWidths.Length != links.Length ||
                        node.connectionLaneCounts.Length != links.Length ||
                        node.connectionOneWay.Length != links.Length)
                    {
                        error = "Road node " + i + " has mismatched lane metadata arrays.";
                        return false;
                    }

                    for (int j = 0; j < links.Length; j++)
                    {
                        float width = node.connectionRoadWidths[j];
                        int lanes = node.connectionLaneCounts[j];
                        if (float.IsNaN(width) || float.IsInfinity(width) ||
                            width < 4f || lanes < 1 || lanes > 4)
                        {
                            error = "Road node " + i + " has invalid lane metadata.";
                            return false;
                        }
                    }
                }
            }

            if (data.turnRestrictions != null)
            {
                for (int i = 0; i < data.turnRestrictions.Length; i++)
                {
                    TurnRestriction restriction = data.turnRestrictions[i];
                    if (restriction == null || restriction.fromNode < 0 ||
                        restriction.fromNode >= data.nodes.Length ||
                        restriction.viaNode < 0 || restriction.viaNode >= data.nodes.Length ||
                        restriction.toNode < 0 || restriction.toNode >= data.nodes.Length ||
                        data.nodes[restriction.fromNode].connections == null ||
                        data.nodes[restriction.viaNode].connections == null ||
                        System.Array.IndexOf(data.nodes[restriction.fromNode].connections,
                            restriction.viaNode) < 0 ||
                        System.Array.IndexOf(data.nodes[restriction.viaNode].connections,
                            restriction.toNode) < 0)
                    {
                        error = "Turn restriction " + i + " references a missing road connection.";
                        return false;
                    }
                }
            }
            return true;
        }

        private sealed class RouteState
        {
            public int previous;
            public int current;
            public int parent;
            public float cost;
            public bool visited;
        }

        public bool TryFindRoute(Vector3 start, Vector3 destination, List<Vector3> result)
        {
            return FindRouteInternal(start, destination, result, false);
        }

        public bool TryFindRouteAvoidingClosures(Vector3 start, Vector3 destination, List<Vector3> result)
        {
            return FindRouteInternal(start, destination, result, true);
        }

        private bool FindRouteInternal(Vector3 start, Vector3 destination,
            List<Vector3> result, bool avoidClosures)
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
            if (avoidClosures &&
                (EdgeIntersectsClosure(start, nodes[startIndex].point.position, closures) ||
                 EdgeIntersectsClosure(nodes[endIndex].point.position, destination, closures)))
                return false;
            List<RouteState> states = new List<RouteState>();
            Dictionary<long, int> stateLookup = new Dictionary<long, int>();
            RouteState initial = new RouteState
            {
                previous = -1, current = startIndex, parent = -1,
                cost = 0f, visited = false
            };
            states.Add(initial);
            stateLookup[StateKey(-1, startIndex)] = 0;
            int destinationState = -1;

            for (int step = 0; step < 100000; step++)
            {
                int currentStateIndex = -1;
                float bestCost = float.PositiveInfinity;
                for (int i = 0; i < states.Count; i++)
                {
                    RouteState candidate = states[i];
                    if (!candidate.visited && candidate.cost < bestCost)
                    {
                        bestCost = candidate.cost;
                        currentStateIndex = i;
                    }
                }

                if (currentStateIndex < 0) break;
                RouteState currentState = states[currentStateIndex];
                currentState.visited = true;
                if (currentState.current == endIndex)
                {
                    destinationState = currentStateIndex;
                    break;
                }

                Node currentNode = nodes[currentState.current];
                if (currentNode == null || currentNode.point == null || currentNode.connections == null)
                    continue;

                for (int i = 0; i < currentNode.connections.Count; i++)
                {
                    int nextIndex = currentNode.connections[i];
                    if (nextIndex < 0 || nextIndex >= nodes.Count || nextIndex == currentState.current)
                        continue;
                    Node nextNode = nodes[nextIndex];
                    if (nextNode == null || nextNode.point == null) continue;
                    if (currentState.previous >= 0 &&
                        IsTurnForbidden(currentState.previous, currentState.current, nextIndex))
                        continue;
                    if (avoidClosures && EdgeIntersectsClosure(
                        currentNode.point.position, nextNode.point.position, closures))
                        continue;

                    float nextCost = currentState.cost +
                        Vector3.Distance(currentNode.point.position, nextNode.point.position);
                    long key = StateKey(currentState.current, nextIndex);
                    if (stateLookup.TryGetValue(key, out int existingIndex))
                    {
                        RouteState existing = states[existingIndex];
                        if (!existing.visited && nextCost < existing.cost)
                        {
                            existing.cost = nextCost;
                            existing.parent = currentStateIndex;
                        }
                    }
                    else
                    {
                        int newIndex = states.Count;
                        states.Add(new RouteState
                        {
                            previous = currentState.current,
                            current = nextIndex,
                            parent = currentStateIndex,
                            cost = nextCost,
                            visited = false
                        });
                        stateLookup[key] = newIndex;
                    }
                }
            }

            if (destinationState < 0) return false;
            List<int> reversedNodes = new List<int>();
            int cursor = destinationState;
            while (cursor >= 0)
            {
                reversedNodes.Add(states[cursor].current);
                cursor = states[cursor].parent;
            }
            result.Add(start);
            for (int i = reversedNodes.Count - 1; i >= 0; i--)
            {
                Transform point = nodes[reversedNodes[i]].point;
                if (point != null) result.Add(point.position);
            }
            result.Add(destination);
            return true;
        }

        private static long StateKey(int previous, int current)
        {
            return ((long)(previous + 1) << 32) | (uint)current;
        }

        private bool IsTurnForbidden(int from, int via, int to)
        {
            if (ContainsTurnRestriction(turnRestrictions, from, via, to) ||
                ContainsTurnRestriction(generatedTurnRestrictions, from, via, to))
                return true;
            return false;
        }

        private static bool ContainsTurnRestriction(List<TurnRestriction> restrictions,
            int from, int via, int to)
        {
            if (restrictions == null) return false;
            for (int i = 0; i < restrictions.Count; i++)
            {
                TurnRestriction restriction = restrictions[i];
                if (restriction != null && restriction.fromNode == from &&
                    restriction.viaNode == via && restriction.toNode == to)
                    return true;
            }
            return false;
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

        public List<int> GetNodeConnections(int index, int previousIndex)
        {
            List<int> result = GetNodeConnections(index);
            if (previousIndex < 0) return result;
            result.RemoveAll(next => IsTurnForbidden(previousIndex, index, next));
            return result;
        }

        public bool IsIntersectionNode(int nodeIndex)
        {
            return nodes != null && nodeIndex >= 0 && nodeIndex < nodes.Count &&
                nodes[nodeIndex] != null && nodes[nodeIndex].connections != null &&
                nodes[nodeIndex].connections.Count >= 3;
        }

        public bool TryGetConnectionLaneInfo(int fromNode, int toNode,
            out float roadWidth, out int laneCount, out bool oneWay)
        {
            roadWidth = 8f;
            laneCount = 1;
            oneWay = false;
            if (nodes == null || fromNode < 0 || fromNode >= nodes.Count ||
                nodes[fromNode] == null || nodes[fromNode].connections == null)
                return false;

            Node node = nodes[fromNode];
            int index = node.connections.IndexOf(toNode);
            if (index < 0) return false;
            if (node.connectionRoadWidths != null && index < node.connectionRoadWidths.Count)
                roadWidth = Mathf.Max(4f, node.connectionRoadWidths[index]);
            if (node.connectionLaneCounts != null && index < node.connectionLaneCounts.Count)
                laneCount = Mathf.Clamp(node.connectionLaneCounts[index], 1, 4);
            if (node.connectionOneWay != null && index < node.connectionOneWay.Count)
                oneWay = node.connectionOneWay[index];
            return true;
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