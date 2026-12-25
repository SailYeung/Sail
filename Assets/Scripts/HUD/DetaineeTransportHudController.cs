using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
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
        [SerializeField] private Transform transportSeat;
        [SerializeField] private Rigidbody transportBody;
        [SerializeField] private float suspectRange = 4f;
        [SerializeField] private float stationArrivalRange = 14f;
        private DetaineeTransportController active;
        private GameObject panel;
        private Transform station;
        private GameObject panel;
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
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var textMesh = label.GetComponent<TextMesh>();
            textMesh.text = "POLICE STATION / BOOKING";
            textMesh.characterSize = 0.12f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            station = marker.transform;
            station.gameObject.SetActive(false);
            station.gameObject.SetActive(false);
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
            if (panel != null) panel.SetActive(has);
            if (station != null) station.gameObject.SetActive(has && active.Suspect.State == SuspectState.Transported);
            if (status != null)
                status.text = has ? "SUBJECT: " + active.Suspect.State.ToString().ToUpperInvariant() :
                    "TRANSPORT: DETAINED SUBJECT REQUIRED";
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
            if (action != null) action.interactable = enabled &&
                !(has && active.Suspect.State == SuspectState.Transported &&
                  (transportBody == null || Vector3.Distance(transportBody.position, station.position) > stationArrivalRange));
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