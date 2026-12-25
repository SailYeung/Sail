using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Builds a lightweight signalized intersection network from the directed
    /// road graph at runtime. Signal heads are procedural greybox props.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrafficSignalNetworkSeeder : MonoBehaviour
    {
        [SerializeField] private MetroPolice.Navigation.RoadNavigationGraph roadGraph;
        [SerializeField] private bool buildOnStart = true;
        [SerializeField, Min(1f)] private float stopLineOffset = 6f;
        [SerializeField, Min(1f)] private float signalDetectionRadius = 20f;
        [SerializeField, Min(1f)] private float leftArrowDuration = 5f;
        [SerializeField, Min(1f)] private float throughGreenDuration = 18f;
        private Transform generatedRoot;
        public int GeneratedIntersectionCount { get; private set; }
        public int GeneratedSignalCount { get; private set; }
        public int GeneratedStopLineCount { get; private set; }
        public bool LastBuildValidationPassed { get; private set; }
        private static Material redMaterial;
        private static Material yellowMaterial;
        private static Material greenMaterial;
        private static Material housingMaterial;
        private static Material markingMaterial;

        private sealed class Approach
        {
            public Vector3 direction;
            public float width;
            public bool oneWay;
        }

        private void Start()
        {
            if (buildOnStart) BuildNetwork();
        }

        public void BuildNetwork()
        {
            if (roadGraph == null) roadGraph = GetComponent<MetroPolice.Navigation.RoadNavigationGraph>();
            if (roadGraph == null || roadGraph.NodeCount == 0)
            {
                Debug.LogWarning("[METRO POLICE] Traffic signal seeder has no loaded road graph.", this);
                return;
            }

            if (generatedRoot != null)
            {
                generatedRoot.gameObject.SetActive(false);
                Destroy(generatedRoot.gameObject);
            }
            generatedRoot = new GameObject("Generated Traffic Signal Network").transform;
            generatedRoot.SetParent(transform, false);
            EnsureMaterials();

            int built = 0;
            GeneratedIntersectionCount = 0;
            GeneratedSignalCount = 0;
            GeneratedStopLineCount = 0;
            LastBuildValidationPassed = false;
            for (int node = 0; node < roadGraph.NodeCount; node++)
            {
                if (!roadGraph.IsIntersectionNode(node)) continue;
                if (BuildIntersection(node)) built++;
            }
            TrafficIntersectionController[] controllers =
                generatedRoot.GetComponentsInChildren<TrafficIntersectionController>(true);
            TrafficSignalController[] signals =
                generatedRoot.GetComponentsInChildren<TrafficSignalController>(true);
            TrafficStopLine[] stopLines =
                generatedRoot.GetComponentsInChildren<TrafficStopLine>(true);
            GeneratedIntersectionCount = controllers.Length;
            GeneratedSignalCount = signals.Length;
            GeneratedStopLineCount = stopLines.Length;

            bool valid = built > 0 && controllers.Length == built &&
                signals.Length > 0 && stopLines.Length >= signals.Length;
            for (int i = 0; i < signals.Length; i++)
                valid &= signals[i] != null && signals[i].HasValidLampConfiguration;
            for (int i = 0; i < controllers.Length; i++)
                valid &= controllers[i] != null && controllers[i].HasValidSignalGroups &&
                    !controllers[i].HasConflictingGreenMovements;
            LastBuildValidationPassed = valid;

            CivilianRoadTrafficAI[] traffic = FindObjectsOfType<CivilianRoadTrafficAI>();
            for (int i = 0; i < traffic.Length; i++)
                if (traffic[i] != null) traffic[i].RefreshStopLines();

            string summary = "[METRO POLICE] Generated " + GeneratedIntersectionCount +
                " signalized intersections, " + GeneratedSignalCount + " signal heads, and " +
                GeneratedStopLineCount + " stop lines. Runtime structure validation: " +
                (LastBuildValidationPassed ? "PASS" : "FAIL") + ". Refreshed " +
                traffic.Length + " traffic AI stop-line caches.";
            if (LastBuildValidationPassed) Debug.Log(summary, this);
            else Debug.LogError(summary + " Inspect generated approach groups and lamp references.", this);
        }

        private bool BuildIntersection(int nodeIndex)
        {
            if (!roadGraph.TryGetNodePosition(nodeIndex, out Vector3 center)) return false;
            List<Approach> approaches = new List<Approach>();

            // A stop line belongs to an incoming directed edge, not merely to
            // every outgoing edge from the junction.
            for (int from = 0; from < roadGraph.NodeCount; from++)
            {
                List<int> connections = roadGraph.GetNodeConnections(from);
                if (!connections.Contains(nodeIndex) ||
                    !roadGraph.TryGetNodePosition(from, out Vector3 fromPosition))
                    continue;
                if (!roadGraph.TryGetConnectionLaneInfo(from, nodeIndex,
                    out float width, out int lanes, out bool oneWay))
                    continue;
                Vector3 direction = center - fromPosition;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.01f) continue;
                approaches.Add(new Approach
                {
                    direction = direction.normalized,
                    width = width,
                    oneWay = oneWay
                });
            }

            if (approaches.Count < 2) return false;
            Vector3 axisA = approaches[0].direction;
            Vector3 axisB = Vector3.zero;
            float leastParallel = 1f;
            for (int i = 1; i < approaches.Count; i++)
            {
                float parallel = Mathf.Abs(Vector3.Dot(axisA, approaches[i].direction));
                if (parallel >= leastParallel) continue;
                leastParallel = parallel;
                axisB = approaches[i].direction;
            }
            if (axisB.sqrMagnitude < 0.01f || leastParallel > 0.95f)
                return false; // A straight road node is not a signalized intersection.
            axisB.Normalize();

            GameObject intersectionObject = new GameObject("Signalized_Intersection_" + nodeIndex.ToString("D4"));
            intersectionObject.transform.SetParent(generatedRoot, false);
            intersectionObject.transform.position = center;
            var controller = intersectionObject.AddComponent<TrafficIntersectionController>();
            controller.SetRoadAxes(axisA, axisB);

            List<TrafficSignalController> axisAThrough = new List<TrafficSignalController>();
            List<TrafficSignalController> axisBThrough = new List<TrafficSignalController>();
            List<TrafficSignalController> axisALeft = new List<TrafficSignalController>();
            List<TrafficSignalController> axisBLeft = new List<TrafficSignalController>();

            for (int i = 0; i < approaches.Count; i++)
            {
                Approach approach = approaches[i];
                bool belongsToA = Mathf.Abs(Vector3.Dot(approach.direction, axisA)) >=
                    Mathf.Abs(Vector3.Dot(approach.direction, axisB));
                Vector3 right = Vector3.Cross(Vector3.up, approach.direction).normalized;
                float carriagewayOffset = approach.oneWay ? 0f : approach.width * 0.25f;
                Vector3 linePosition = center - approach.direction *
                    Mathf.Clamp(stopLineOffset, 3f, approach.width * 0.45f) +
                    right * carriagewayOffset;
                Quaternion approachRotation = Quaternion.LookRotation(approach.direction, Vector3.up);

                CreateStopLineMarking(intersectionObject.transform, linePosition,
                    approach.direction, approach.width, approach.oneWay);

                Vector3 roadsidePosition = center - approach.direction * 2f +
                    right * (approach.width * 0.5f + 1.1f);
                CreateSignalPole(intersectionObject.transform,
                    roadsidePosition + Vector3.up * 2.1f);
                Vector3 headPosition = roadsidePosition + Vector3.up * 4.2f;
                Quaternion headRotation = Quaternion.LookRotation(-approach.direction, Vector3.up);
                TrafficSignalController through = CreateSignalHead(
                    intersectionObject.transform, "ThroughSignal_" + i, headPosition,
                    headRotation, false);
                TrafficSignalController left = CreateSignalHead(
                    intersectionObject.transform, "LeftArrowSignal_" + i,
                    headPosition + Vector3.up * 1.35f, headRotation, true);

                if (belongsToA)
                {
                    axisAThrough.Add(through);
                    axisALeft.Add(left);
                }
                else
                {
                    axisBThrough.Add(through);
                    axisBLeft.Add(left);
                }

                CreateStopLine(intersectionObject.transform, "StopLine_Straight_" + i,
                    linePosition, approachRotation, through, RoadTurnDirection.Straight);
                CreateStopLine(intersectionObject.transform, "StopLine_Right_" + i,
                    linePosition, approachRotation, through, RoadTurnDirection.Right);
                CreateStopLine(intersectionObject.transform, "StopLine_Left_" + i,
                    linePosition, approachRotation, left, RoadTurnDirection.Left);
            }

            controller.ConfigureSignalGroups(axisAThrough.ToArray(), axisBThrough.ToArray(),
                axisALeft.ToArray(), axisBLeft.ToArray(), axisA, axisB,
                leftArrowDuration, throughGreenDuration);
            return true;
        }

        private TrafficSignalController CreateSignalHead(Transform parent, string name,
            Vector3 position, Quaternion rotation, bool leftArrowOnly)
        {
            GameObject head = new GameObject(name);
            head.transform.SetParent(parent, false);
            head.transform.position = position;
            head.transform.rotation = rotation;

            GameObject housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "SignalHousing";
            housing.transform.SetParent(head.transform, false);
            housing.transform.localPosition = Vector3.zero;
            housing.transform.localScale = new Vector3(0.62f, leftArrowOnly ? 0.48f : 1.55f, 0.28f);
            Object.Destroy(housing.GetComponent<Collider>());
            housing.GetComponent<Renderer>().sharedMaterial = housingMaterial;

            var signal = head.AddComponent<TrafficSignalController>();
            Renderer red = null;
            Renderer yellow = null;
            Renderer green = null;
            Renderer arrowRenderer = null;
            Renderer arrowYellowRenderer = null;
            if (leftArrowOnly)
            {
                arrowRenderer = CreateArrowLamp(head.transform, "LeftArrowLampGreen",
                    greenMaterial, 0.17f);
                arrowYellowRenderer = CreateArrowLamp(head.transform, "LeftArrowLampYellow",
                    yellowMaterial, 0.175f);
            }
            else
            {
                red = CreateLamp(head.transform, "RedLamp",
                    new Vector3(0f, 0.48f, 0.17f), redMaterial);
                yellow = CreateLamp(head.transform, "YellowLamp",
                    new Vector3(0f, 0f, 0.17f), yellowMaterial);
                green = CreateLamp(head.transform, "GreenLamp",
                    new Vector3(0f, -0.48f, 0.17f), greenMaterial);
            }
            signal.ConfigureLamps(red, yellow, green, arrowRenderer, arrowYellowRenderer, true);
            return signal;
        }

        private static Renderer CreateLamp(Transform parent, string name, Vector3 localPosition, Material material)
        {
            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = name;
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = localPosition;
            lamp.transform.localScale = Vector3.one * 0.26f;
            Object.Destroy(lamp.GetComponent<Collider>());
            Renderer renderer = lamp.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Renderer CreateArrowLamp(Transform parent, string name,
            Material material, float localZ)
        {
            GameObject arrow = new GameObject(name);
            arrow.transform.SetParent(parent, false);
            arrow.transform.localPosition = new Vector3(0f, 0f, localZ);
            var filter = arrow.AddComponent<MeshFilter>();
            var renderer = arrow.AddComponent<MeshRenderer>();
            Mesh mesh = new Mesh { name = "Left Turn Arrow" };
            mesh.vertices = new[]
            {
                new Vector3(0.28f, 0f, 0f), new Vector3(0.05f, 0.22f, 0f),
                new Vector3(0.05f, 0.09f, 0f), new Vector3(-0.28f, 0.09f, 0f),
                new Vector3(-0.28f, -0.09f, 0f), new Vector3(0.05f, -0.09f, 0f),
                new Vector3(0.05f, -0.22f, 0f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 6 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void CreateSignalPole(Transform parent, Vector3 position)
        {
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "TrafficSignalPole";
            pole.transform.SetParent(parent, false);
            pole.transform.position = position;
            pole.transform.localScale = new Vector3(0.16f, 2.1f, 0.16f);
            Object.Destroy(pole.GetComponent<Collider>());
            pole.GetComponent<Renderer>().sharedMaterial = housingMaterial;
        }

        private void CreateStopLine(Transform parent, string name, Vector3 position,
            Quaternion rotation, TrafficSignalController signal, RoadTurnDirection turn)
        {
            GameObject stopLine = new GameObject(name);
            stopLine.transform.SetParent(parent, false);
            stopLine.transform.position = position;
            stopLine.transform.rotation = rotation;
            var component = stopLine.AddComponent<TrafficStopLine>();
            component.Configure(signal, signalDetectionRadius, true, turn);
        }

        private static void CreateStopLineMarking(Transform parent, Vector3 position,
            Vector3 direction, float roadWidth, bool oneWay)
        {
            GameObject marking = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marking.name = "StopLine_Marking";
            marking.transform.SetParent(parent, false);
            marking.transform.position = position + Vector3.up * 0.1f;
            marking.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            float width = oneWay ? roadWidth * 0.9f : roadWidth * 0.45f;
            marking.transform.localScale = new Vector3(width, 0.035f, 0.28f);
            Object.Destroy(marking.GetComponent<Collider>());
            marking.GetComponent<Renderer>().sharedMaterial = markingMaterial;
        }

        private static void EnsureMaterials()
        {
            if (redMaterial != null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            redMaterial = new Material(shader) { color = new Color(0.85f, 0.06f, 0.04f) };
            yellowMaterial = new Material(shader) { color = new Color(1f, 0.62f, 0.04f) };
            greenMaterial = new Material(shader) { color = new Color(0.05f, 0.8f, 0.18f) };
            housingMaterial = new Material(shader) { color = new Color(0.035f, 0.04f, 0.045f) };
            markingMaterial = new Material(shader) { color = new Color(0.92f, 0.92f, 0.88f) };
        }
    }
}
