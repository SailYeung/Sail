using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using System.Collections.Generic;
using MetroPolice.Police;
using MetroPolice.Vehicles;
using MetroPolice.Navigation;

namespace MetroPolice.HUD
{
    /// <summary>Minimal patrol-car detainee transport and station hand-off workflow.</summary>
    [DisallowMultipleComponent]
    public sealed class DetaineeTransportHudController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private RoadNavigationGraph roadGraph;
        [SerializeField] private MobileMinimapController minimap;
        private readonly List<Vector3> stationRoute = new List<Vector3>();
        private float nextStationRouteRefresh;
        private bool stationRouteActive;
        private bool stationRouteAvailable = true;
        [SerializeField] private Transform transportSeat;
        [SerializeField] private Rigidbody transportBody;
        [SerializeField] private float suspectRange = 4f;
        [SerializeField] private float stationArrivalRange = 14f;
        private DetaineeTransportController active;
        private GameObject panel;
        private Transform station;
        private Text status;
        private Button action;
        private Text actionLabel;
        private float nextScan;

        private void Start()
        {
            BuildHud();
            CreateStationMarker();
        }

        private void Update()
        {
            if (player == null) return;
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.25f;
                RefreshTarget();
            }
            UpdateHud();
            RefreshStationNavigation();
        }

        private void RefreshStationNavigation()
        {
            bool transporting = active != null && active.Suspect != null &&
                active.Suspect.State == SuspectState.Transported && station != null &&
                transportBody != null && roadGraph != null && minimap != null;
            if (!transporting)
            {
                if (stationRouteActive)
                {
                    minimap.ClearRoute();
                    minimap.ClearWaypoint();
                    stationRouteActive = false;
                    stationRouteAvailable = true;
                }
                return;
            }

            stationRouteActive = true;
            if (Time.time < nextStationRouteRefresh) return;
            nextStationRouteRefresh = Time.time + 2f;
            minimap.SetWaypointPosition(station.position);
            if (roadGraph.TryFindRouteAvoidingClosures(transportBody.position, station.position, stationRoute))
            {
                minimap.SetRoute(stationRoute);
                stationRouteActive = true;
                stationRouteAvailable = true;
            }
            else
            {
                minimap.ClearRoute();
                stationRouteAvailable = false;
            }
        }

        private void RefreshTarget()
        {
            if (active != null && active.Suspect != null &&
                active.Suspect.State != SuspectState.Booked &&
                active.Suspect.State != SuspectState.Released) return;

            SuspectBehaviorAI[] all = FindObjectsByType<SuspectBehaviorAI>(FindObjectsSortMode.None);
            SuspectBehaviorAI nearest = null;
            float best = suspectRange * suspectRange;
            foreach (var candidate in all)
            {
                if (candidate == null || !candidate.isActiveAndEnabled ||
                    (candidate.State != SuspectState.Detained && candidate.State != SuspectState.Escorted))
                    continue;
                float distance = (candidate.transform.position - player.position).sqrMagnitude;
                if (distance < best) { best = distance; nearest = candidate; }
            }
            if (nearest == null) { active = null; return; }

            if (transportSeat == null)
            {
                foreach (var patrol in PoliceVehicleController.ActivePatrolVehicles)
                {
                    if (patrol == null) continue;
                    Transform seat = patrol.transform.Find("DetaineeSeat");
                    if (seat == null) continue;
                    transportSeat = seat;
                    transportBody = patrol.GetComponent<Rigidbody>();
                    break;
                }
            }

            active = nearest.GetComponent<DetaineeTransportController>();
            if (active == null && nearest.GetComponent<NavMeshAgent>() != null)
                active = nearest.gameObject.AddComponent<DetaineeTransportController>();
            if (active != null)
                active.Configure(nearest, player, transportSeat, transportBody, station);
        }

        private void CreateStationMarker()
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "METRO POLICE - Station Booking Drop-off";
            Vector3 stationPosition = player != null ? player.position + player.forward * 45f : Vector3.zero;
            if (roadGraph != null)
            {
                float bestScore = float.PositiveInfinity;
                for (int i = 0; i < roadGraph.NodeCount; i++)
                {
                    if (!roadGraph.TryGetNodePosition(i, out Vector3 nodePosition)) continue;
                    float distance = Vector3.Distance(player != null ? player.position : Vector3.zero, nodePosition);
                    if (distance < 35f || distance > 110f) continue;
                    float score = Mathf.Abs(distance - 65f);
                    if (score < bestScore) { bestScore = score; stationPosition = nodePosition; }
                }
            }
            marker.transform.position = stationPosition + Vector3.up * 0.08f;
            marker.transform.localScale = new Vector3(3f, 0.08f, 3f);
            Collider collider = marker.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = marker.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (renderer != null && shader != null)
            {
                var material = new Material(shader);
                material.color = new Color(0.08f, 0.28f, 0.38f);
                renderer.sharedMaterial = material;
            }
            var label = new GameObject("StationLabel", typeof(TextMesh));
            label.transform.SetParent(marker.transform, false);
            label.transform.localPosition = Vector3.up * 1.4f;
            label.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var textMesh = label.GetComponent<TextMesh>();
            textMesh.text = "POLICE STATION / BOOKING";
            textMesh.characterSize = 0.12f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            station = marker.transform;
            station.gameObject.SetActive(false);
            CreateStationExterior(stationPosition);
        }

        private void CreateStationExterior(Vector3 roadPosition)
        {
            Vector3 roadDirection = player != null ? player.forward : Vector3.forward;
            if (roadGraph != null)
            {
                int nearestNode = -1;
                float nearestDistance = float.PositiveInfinity;
                for (int i = 0; i < roadGraph.NodeCount; i++)
                {
                    if (!roadGraph.TryGetNodePosition(i, out Vector3 point)) continue;
                    float distance = (point - roadPosition).sqrMagnitude;
                    if (distance < nearestDistance) { nearestDistance = distance; nearestNode = i; }
                }
                if (nearestNode >= 0)
                {
                    var connections = roadGraph.GetNodeConnections(nearestNode);
                    if (connections.Count > 0 && roadGraph.TryGetNodePosition(connections[0], out Vector3 neighbour))
                        roadDirection = neighbour - roadPosition;
                }
            }
            roadDirection.y = 0f;
            if (roadDirection.sqrMagnitude < 0.01f) roadDirection = Vector3.forward;
            roadDirection.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, roadDirection).normalized;
            Vector3 buildingBase = roadPosition + side * 17f;
            Vector3 halfExtents = new Vector3(7f, 2.2f, 5.5f);
            if (Physics.CheckBox(buildingBase + Vector3.up * 3f, halfExtents,
                Quaternion.LookRotation(-side, Vector3.up), ~0, QueryTriggerInteraction.Ignore))
            {
                buildingBase = roadPosition - side * 17f;
                if (Physics.CheckBox(buildingBase + Vector3.up * 3f, halfExtents,
                    Quaternion.LookRotation(side, Vector3.up), ~0, QueryTriggerInteraction.Ignore))
                    return;
                side = -side;
            }

            GameObject root = new GameObject("METRO POLICE - Station Exterior Proxy");
            root.transform.SetPositionAndRotation(buildingBase, Quaternion.LookRotation(-side, Vector3.up));
            CreateStationPart(root.transform, "StationMainBuilding", new Vector3(0f, 2.6f, 0f),
                new Vector3(14f, 5.2f, 11f), new Color(0.34f, 0.39f, 0.43f));
            CreateStationPart(root.transform, "StationRoof", new Vector3(0f, 5.25f, 0f),
                new Vector3(14.5f, 0.3f, 11.5f), new Color(0.08f, 0.12f, 0.16f));
            CreateStationPart(root.transform, "StationEntrance", new Vector3(0f, 1.2f, 5.56f),
                new Vector3(1.6f, 2.4f, 0.12f), new Color(0.06f, 0.12f, 0.16f));
            CreateStationPart(root.transform, "StationWindowLeft", new Vector3(-4f, 3f, 5.56f),
                new Vector3(2.5f, 1.4f, 0.12f), new Color(0.12f, 0.28f, 0.36f));
            CreateStationPart(root.transform, "StationWindowRight", new Vector3(4f, 3f, 5.56f),
                new Vector3(2.5f, 1.4f, 0.12f), new Color(0.12f, 0.28f, 0.36f));
            GameObject sign = new GameObject("StationSign", typeof(TextMesh));
            sign.transform.SetParent(root.transform, false);
            sign.transform.localPosition = new Vector3(0f, 4.55f, 5.62f);
            var signText = sign.GetComponent<TextMesh>();
            signText.text = "METRO POLICE";
            signText.fontSize = 72;
            signText.characterSize = 0.075f;
            signText.anchor = TextAnchor.MiddleCenter;
            signText.alignment = TextAlignment.Center;
            signText.color = Color.white;
        }

        private static void CreateStationPart(Transform parent, string name, Vector3 localPosition,
            Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            Renderer renderer = part.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (renderer != null && shader != null)
            {
                Material material = new Material(shader);
                material.color = color;
                renderer.sharedMaterial = material;
            }
        }

        private void BuildHud()
        {
            panel = new GameObject("DetaineeTransportPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.12f);
            rect.sizeDelta = new Vector2(460f, 108f);
            panel.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.11f, 0.9f);
            status = MakeText(panel.transform, "Transport: no detained subject", new Vector2(0.5f, 0.72f), new Vector2(430f, 34f));
            var buttonObject = new GameObject("TransportAction", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(panel.transform, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.25f);
            buttonRect.sizeDelta = new Vector2(300f, 42f);
            buttonObject.GetComponent<Image>().color = new Color(0.12f, 0.28f, 0.36f, 1f);
            action = buttonObject.GetComponent<Button>();
            action.onClick.AddListener(PerformAction);
            actionLabel = MakeText(buttonObject.transform, "ESCORT", Vector2.one * 0.5f, new Vector2(290f, 38f));
        }

        private static Text MakeText(Transform parent, string value, Vector2 anchor, Vector2 size)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = size;
            var label = go.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = value;
            label.fontSize = 20;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }

        private void UpdateHud()
        {
            bool has = active != null && active.Suspect != null;
            if (panel != null) panel.SetActive(has);
            if (station != null) station.gameObject.SetActive(has && active.Suspect.State == SuspectState.Transported);
            if (status != null)
                status.text = has && active.Suspect.State == SuspectState.Transported
                    ? (stationRouteAvailable ? "SUBJECT TRANSPORTED - FOLLOW MINIMAP ROUTE" : "NO OPEN ROAD ROUTE TO STATION")
                    : has ? "SUBJECT: " + active.Suspect.State.ToString().ToUpperInvariant()
                    : "TRANSPORT: DETAINED SUBJECT REQUIRED";
            if (actionLabel == null) return;
            string label = "NO SUBJECT";
            bool enabled = has;
            if (has)
            {
                switch (active.Suspect.State)
                {
                    case SuspectState.Detained: label = "ESCORT TO PATROL CAR"; break;
                    case SuspectState.Escorted: label = active.IsLoaded ? "TRANSPORTED" : "LOAD INTO PATROL CAR"; break;
                    case SuspectState.Transported:
                        float distance = transportBody != null && station != null ?
                            Vector3.Distance(transportBody.position, station.position) : 999f;
                        label = distance <= stationArrivalRange ? "UNLOAD AT STATION" : "DRIVE TO STATION";
                        break;
                    case SuspectState.AtStation: label = "COMPLETE BOOKING"; break;
                    case SuspectState.Booked: label = "BOOKING COMPLETE"; enabled = false; break;
                }
            }
            actionLabel.text = label;
            if (action != null)
            {
                bool transportReadyForUnload = transportBody != null && station != null &&
                    Vector3.Distance(transportBody.position, station.position) <= stationArrivalRange;
                action.interactable = enabled &&
                    !(has && active.Suspect.State == SuspectState.Transported && !transportReadyForUnload);
            }
        }

        private void PerformAction()
        {
            if (active == null || active.Suspect == null) return;
            switch (active.Suspect.State)
            {
                case SuspectState.Detained: active.BeginEscort(); break;
                case SuspectState.Escorted:
                    if (!active.IsLoaded) active.LoadIntoTransport();
                    break;
                case SuspectState.Transported: active.UnloadAtStation(); break;
                case SuspectState.AtStation: active.CompleteBooking(); break;
            }
        }
    }
}