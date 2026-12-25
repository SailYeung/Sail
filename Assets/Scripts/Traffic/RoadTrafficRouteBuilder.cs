using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Navigation;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Builds a directional lane waypoint chain from the generated road graph.
    /// The offset keeps vehicles on one side of the road centreline.
    /// </summary>
    public sealed class RoadTrafficRouteBuilder : MonoBehaviour
    {
        [SerializeField] private RoadNavigationGraph roadGraph;
        [SerializeField, Min(3)] private int minimumRouteNodes = 12;
        [SerializeField, Min(4)] private int maximumRouteNodes = 32;
        [SerializeField, Min(0f)] private float laneOffset = 1.8f;
        [SerializeField] private float roadHeightOffset = 0.2f;
        [SerializeField, Min(1)] private int buildAttempts = 20;

        public bool TryBuildRandomRoute(Transform routeParent, List<Transform> output)
        {
            if (routeParent == null || output == null || roadGraph == null ||
                roadGraph.NodeCount < minimumRouteNodes) return false;

            output.Clear();
            int chosenStart = -1;
            List<int> path = new List<int>();
            int targetLength = Random.Range(minimumRouteNodes, maximumRouteNodes + 1);

            for (int attempt = 0; attempt < buildAttempts; attempt++)
            {
                path.Clear();
                int start = Random.Range(0, roadGraph.NodeCount);
                if (roadGraph.GetNodeConnections(start).Count == 0) continue;
                path.Add(start);
                int previous = -1;
                int current = start;

                while (path.Count < targetLength)
                {
                    List<int> options = roadGraph.GetNodeConnections(current, previous);
                    options.RemoveAll(index => index == previous || path.Contains(index));
                    if (options.Count == 0) break;
                    int next = options[Random.Range(0, options.Count)];
                    previous = current;
                    current = next;
                    path.Add(current);
                }

                if (path.Count >= minimumRouteNodes)
                {
                    chosenStart = start;
                    break;
                }
            }

            if (chosenStart < 0 || path.Count < minimumRouteNodes) return false;

            int preferredLaneIndex = Random.Range(0, 2);
            for (int i = 0; i < path.Count; i++)
            {
                if (!roadGraph.TryGetNodePosition(path[i], out Vector3 position))
                {
                    output.Clear();
                    return false;
                }

                int fromNode = i < path.Count - 1 ? path[i] : path[i - 1];
                int toNode = i < path.Count - 1 ? path[i + 1] : path[i];
                if (!roadGraph.TryGetConnectionLaneInfo(fromNode, toNode,
                    out float roadWidth, out int laneCount, out bool oneWay))
                {
                    roadWidth = Mathf.Max(4f, laneOffset * 2f);
                    laneCount = 1;
                    oneWay = false;
                }
                bool isIntersection = roadGraph.IsIntersectionNode(path[i]);
                RoadTurnDirection turnDirection = RoadTurnDirection.Straight;
                if (isIntersection && i > 0 && i < path.Count - 1 &&
                    roadGraph.TryGetNodePosition(path[i - 1], out Vector3 turnPrevious) &&
                    roadGraph.TryGetNodePosition(path[i + 1], out Vector3 turnNext))
                {
                    Vector3 incoming = position - turnPrevious;
                    Vector3 outgoing = turnNext - position;
                    incoming.y = 0f;
                    outgoing.y = 0f;
                    if (incoming.sqrMagnitude > 0.001f && outgoing.sqrMagnitude > 0.001f)
                    {
                        float signedTurn = Vector3.SignedAngle(incoming, outgoing, Vector3.up);
                        if (signedTurn < -30f) turnDirection = RoadTurnDirection.Left;
                        else if (signedTurn > 30f) turnDirection = RoadTurnDirection.Right;
                    }
                }

                // Select the approach lane using the movement at the next
                // intersection, not the turn that was made at the previous node.
                RoadTurnDirection upcomingTurn = RoadTurnDirection.Straight;
                if (i + 1 < path.Count - 1 && roadGraph.IsIntersectionNode(path[i + 1]) &&
                    roadGraph.TryGetNodePosition(path[i + 1], out Vector3 upcomingNode) &&
                    roadGraph.TryGetNodePosition(path[i + 2], out Vector3 upcomingExit))
                {
                    Vector3 incoming = upcomingNode - position;
                    Vector3 outgoing = upcomingExit - upcomingNode;
                    incoming.y = 0f;
                    outgoing.y = 0f;
                    if (incoming.sqrMagnitude > 0.001f && outgoing.sqrMagnitude > 0.001f)
                    {
                        float signedTurn = Vector3.SignedAngle(incoming, outgoing, Vector3.up);
                        if (signedTurn < -30f) upcomingTurn = RoadTurnDirection.Left;
                        else if (signedTurn > 30f) upcomingTurn = RoadTurnDirection.Right;
                    }
                }

                int laneIndex = Mathf.Clamp(preferredLaneIndex, 0, laneCount - 1);
                if (laneCount > 1 && upcomingTurn == RoadTurnDirection.Left)
                    laneIndex = oneWay ? laneCount - 1 : 0;
                else if (laneCount > 1 && upcomingTurn == RoadTurnDirection.Right)
                    laneIndex = oneWay ? 0 : laneCount - 1;
                RoadLaneWaypointData laneData;

                Vector3 tangent;
                if (i == 0)
                {
                    if (!roadGraph.TryGetNodePosition(path[i + 1], out Vector3 next)) continue;
                    tangent = next - position;
                }
                else if (i == path.Count - 1)
                {
                    if (!roadGraph.TryGetNodePosition(path[i - 1], out Vector3 previous)) continue;
                    tangent = position - previous;
                }
                else
                {
                    roadGraph.TryGetNodePosition(path[i - 1], out Vector3 previous);
                    roadGraph.TryGetNodePosition(path[i + 1], out Vector3 next);
                    tangent = next - previous;
                }

                tangent.y = 0f;
                if (tangent.sqrMagnitude < 0.001f) continue;
                Vector3 right = Vector3.Cross(Vector3.up, tangent.normalized);
                GameObject point = new GameObject("TrafficLanePoint_" + i.ToString("D2"));
                point.transform.SetParent(routeParent, false);
                bool isMerge = false;
                if (i > 0 && roadGraph.TryGetConnectionLaneInfo(path[i - 1], path[i],
                    out float incomingWidth, out int incomingLaneCount, out bool incomingOneWay))
                    isMerge = incomingLaneCount > laneCount && incomingOneWay == oneWay;

                laneData = point.AddComponent<RoadLaneWaypointData>();
                laneData.Configure(roadWidth, laneCount, laneIndex, oneWay,
                    isIntersection, isMerge, turnDirection, path[i]);
                float offset = isIntersection ? 0f : laneData.GetLaneOffset(laneIndex);
                point.transform.position = position + right * offset + Vector3.up * roadHeightOffset;
                output.Add(point.transform);
            }

            return output.Count >= minimumRouteNodes;
        }
    }
}
