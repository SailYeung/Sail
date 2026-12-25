using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using MetroPolice.Navigation;
using MetroPolice.Traffic;
using MetroPolice.UI;

namespace MetroPolice.Towing
{
    public enum TowServiceState { Idle, EnRoute, Positioning, Loading, Departing, Complete }

    /// <summary>
    /// First-pass roadside tow dispatch: request, arrival, flatbed loading and removal
    /// of the recovered vehicle from the active civilian traffic pool.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TowServiceManager : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private RoadNavigationGraph roadGraph;
        private readonly List<Vector3> truckRoute = new List<Vector3>();
        private int truckRouteIndex;
        private readonly RaycastHit[] towObstacleHits = new RaycastHit[12];
        [SerializeField, Min(0.2f)] private float towObstacleRadius = 0.85f;
        [SerializeField, Min(0.5f)] private float towObstacleLookAhead = 3.5f;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text heading;
        [SerializeField] private Text details;
        [SerializeField] private Text status;
        [SerializeField] private MobileActionButton requestButton;
        [SerializeField, Min(2f)] private float interactionRadius = 9f;
        [SerializeField, Min(3f)] private float truckApproachSpeed = 9f;
        [SerializeField, Min(3f)] private float truckDepartureSpeed = 12f;

        private TowServiceState state;
        private CivilianRoadTrafficAI selectedVehicle;
        private GameObject towTruck;
        private Vector3 destination;
        private Vector3 departureTarget;
        private Vector3 loadStartLocalPosition;
        private Quaternion loadStartLocalRotation;
        private float stateTimer;
        private float towBlockedDuration;
        [SerializeField, Min(1f)] private float maximumBlockedWait = 15f;
        [SerializeField, Min(0.5f)] private float loadingDuration = 2.4f;

        public TowServiceState State => state;

        private void Awake()
        {
            if (roadGraph == null) roadGraph = FindFirstObjectByType<RoadNavigationGraph>();
        }

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (state == TowServiceState.Idle || state == TowServiceState.Complete)
                FindEligibleVehicle();

            if (requestButton != null && requestButton.WasPressedThisFrame)
            {
                if (state == TowServiceState.Idle || state == TowServiceState.Complete)
                    RequestTow();
            }

            switch (state)
            {
                case TowServiceState.EnRoute:
                    MoveTruck(destination, truckApproachSpeed);
                    if (towTruck == null) break;
                    if (FlatDistance(towTruck.transform.position, destination) < 1.4f)
                    {
                        towTruck.transform.position = destination;
                        state = TowServiceState.Positioning;
                        stateTimer = 0f;
                    }
                    break;
                case TowServiceState.Positioning:
                    stateTimer += Time.deltaTime;
                    if (stateTimer >= 1.2f) LoadVehicle();
                    break;
                case TowServiceState.Loading:
                    stateTimer += Time.deltaTime;
                    AnimateLoading();
                    if (stateTimer >= loadingDuration) BeginDeparture();
                    break;
                case TowServiceState.Departing:
                    MoveTruck(departureTarget, truckDepartureSpeed);
                    if (towTruck == null) break;
                    if (FlatDistance(towTruck.transform.position, departureTarget) < 2f)
                    {
                        if (selectedVehicle != null)
                        {
                            if (towTruck != null && selectedVehicle.transform.parent == towTruck.transform)
                                selectedVehicle.transform.SetParent(null, true);
                            selectedVehicle.CompleteRecoveryTransport();
                            Destroy(selectedVehicle.gameObject, 0.1f);
                        }
                        state = TowServiceState.Complete;
                        if (towTruck != null) Destroy(towTruck, 0.2f);
                        towTruck = null;
                        selectedVehicle = null;
                    }
                    break;
            }

            RefreshHud();
        }

        private void FindEligibleVehicle()
        {
            if (player == null) return;
            CivilianRoadTrafficAI[] vehicles =
                FindObjectsByType<CivilianRoadTrafficAI>(FindObjectsSortMode.None);
            CivilianRoadTrafficAI nearest = null;
            float best = interactionRadius * interactionRadius;
            for (int i = 0; i < vehicles.Length; i++)
            {
                var candidate = vehicles[i];
                if (candidate == null || !candidate.isActiveAndEnabled ||
                    candidate.IsBeingRecovered || candidate.IsRouteFinished || !candidate.CanBeRecovered) continue;
                if (candidate.CurrentSpeed > 0.45f && !candidate.IsPulledOverForPolice &&
                    !candidate.IsStoppedForSignal) continue;
                float distance = (candidate.transform.position - player.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = candidate;
                }
            }
            selectedVehicle = nearest;
            if (panel != null) panel.SetActive(nearest != null);
        }

        private void RequestTow()
        {
            if (selectedVehicle == null || player == null || state == TowServiceState.EnRoute ||
                state == TowServiceState.Loading || state == TowServiceState.Departing) return;
            if (!selectedVehicle.CanBeRecovered || (selectedVehicle.CurrentSpeed > 0.45f &&
                !selectedVehicle.IsPulledOverForPolice))
            {
                SetStatus("Vehicle must be stopped before recovery.");
                return;
            }
            if (!selectedVehicle.BeginRecoveryTransport())
            {
                SetStatus("Tow request could not be accepted.");
                return;
            }

            Vector3 direction = selectedVehicle.transform.position - player.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) direction = player.forward;
            direction.Normalize();

            destination = selectedVehicle.transform.position + direction * 7.5f;
            destination.y = selectedVehicle.transform.position.y;
            Vector3 spawn = selectedVehicle.transform.position - direction * 24f;
            spawn.y = selectedVehicle.transform.position.y;
            towTruck = CreateTowTruck(spawn, Quaternion.LookRotation(direction, Vector3.up));
            if (!TryFindRoadDepartureTarget(destination, direction, out departureTarget))
            {
                AbortRecovery("Tow unit could not find a safe road departure point.");
                return;
            }
            if (!BuildTruckRoute(destination))
            {
                AbortRecovery("Tow unit could not find a drivable road route to the vehicle.");
                return;
            }
            state = TowServiceState.EnRoute;
            stateTimer = 0f;
            towBlockedDuration = 0f;
            SetStatus("Tow unit dispatched. Estimated arrival: en route.");
        }

        private void LoadVehicle()
        {
            if (selectedVehicle == null || towTruck == null)
            {
                AbortRecovery("Recovery cancelled: target vehicle unavailable.");
                return;
            }

            state = TowServiceState.Loading;
            selectedVehicle.transform.SetParent(towTruck.transform, true);
            loadStartLocalPosition = selectedVehicle.transform.localPosition;
            loadStartLocalRotation = selectedVehicle.transform.localRotation;
            stateTimer = 0f;
            SetStatus("Tow operator securing vehicle to flatbed.");
        }

        private void AnimateLoading()
        {
            if (selectedVehicle == null) return;
            float t = Mathf.Clamp01(stateTimer / Mathf.Max(0.5f, loadingDuration));
            t = t * t * (3f - 2f * t);
            selectedVehicle.transform.localPosition = Vector3.Lerp(loadStartLocalPosition,
                new Vector3(0f, 1.05f, -4.3f), t);
            selectedVehicle.transform.localRotation = Quaternion.Slerp(loadStartLocalRotation,
                Quaternion.identity, t);
        }

        private void BeginDeparture()
        {
            // Keep the recovered vehicle reserved in the traffic pool until the
            // truck has completed its departure animation.
            if (!BuildTruckRoute(departureTarget))
            {
                AbortRecovery("Tow departure route unavailable; vehicle recovery cancelled.");
                return;
            }
            state = TowServiceState.Departing;
            SetStatus("Vehicle loaded. Tow unit departing.");
        }

        private bool TryFindRoadDepartureTarget(Vector3 origin, Vector3 direction, out Vector3 target)
        {
            target = origin;
            if (roadGraph == null) return false;
            float bestScore = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < roadGraph.NodeCount; i++)
            {
                if (!roadGraph.TryGetNodePosition(i, out Vector3 candidate)) continue;
                Vector3 offset = candidate - origin;
                offset.y = 0f;
                float along = Vector3.Dot(offset, direction);
                if (along < 25f || along > 85f) continue;
                float lateral = (offset - direction * along).magnitude;
                if (lateral > 16f) continue;
                float score = Mathf.Abs(along - 45f) + lateral * 2f;
                if (score >= bestScore) continue;
                bestScore = score;
                target = candidate;
                found = true;
            }
            return found;
        }

        private bool BuildTruckRoute(Vector3 target)
        {
            truckRoute.Clear();
            truckRouteIndex = 0;
            if (roadGraph == null || !roadGraph.TryFindRouteAvoidingClosures(
                towTruck != null ? towTruck.transform.position : target, target, truckRoute))
                return false;
            return truckRoute.Count > 1;
        }

        private void MoveTruck(Vector3 target, float speed)
        {
            if (towTruck == null || truckRoute.Count == 0) return;
            while (truckRouteIndex < truckRoute.Count - 1 &&
                FlatDistance(towTruck.transform.position, truckRoute[truckRouteIndex]) < 2f)
                truckRouteIndex++;

            Vector3 waypoint = truckRoute[Mathf.Clamp(truckRouteIndex, 0, truckRoute.Count - 1)];
            Vector3 toWaypoint = waypoint - towTruck.transform.position;
            toWaypoint.y = 0f;
            if (toWaypoint.sqrMagnitude < 0.01f) return;

            Vector3 direction = toWaypoint.normalized;
            if (IsTowPathBlocked(direction, Mathf.Min(towObstacleLookAhead,
                Mathf.Max(1.25f, toWaypoint.magnitude))))
            {
                towBlockedDuration += Time.deltaTime;
                SetStatus("Tow unit waiting for a clear path.");
                if (towBlockedDuration >= maximumBlockedWait)
                    AbortRecovery("Tow unit could not pass the obstruction. Recovery cancelled safely.");
                return;
            }

            towBlockedDuration = 0f;
            Vector3 next = Vector3.MoveTowards(towTruck.transform.position, waypoint, speed * Time.deltaTime);
            towTruck.transform.position = next;
            Vector3 steering = waypoint - next;
            steering.y = 0f;
            if (steering.sqrMagnitude > 0.01f)
                towTruck.transform.rotation = Quaternion.RotateTowards(towTruck.transform.rotation,
                    Quaternion.LookRotation(steering.normalized, Vector3.up), 100f * Time.deltaTime);
        }

        private bool IsTowPathBlocked(Vector3 direction, float distance)
        {
            if (towTruck == null) return true;
            Vector3 origin = towTruck.transform.position + Vector3.up * 0.75f;
            int count = Physics.SphereCastNonAlloc(origin, towObstacleRadius, direction,
                towObstacleHits, distance, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = towObstacleHits[i].collider;
                if (hit == null || hit.isTrigger || hit.transform.IsChildOf(towTruck.transform))
                    continue;
                if (selectedVehicle != null &&
                    (hit.transform == selectedVehicle.transform ||
                     hit.transform.IsChildOf(selectedVehicle.transform)))
                    continue;
                return true;
            }
            return false;
        }

        private void AbortRecovery(string message)
        {
            if (selectedVehicle != null && selectedVehicle.isActiveAndEnabled)
            {
                // Detach the target before restoring its own route and physics.
                if (towTruck != null && selectedVehicle.transform.parent == towTruck.transform)
                    selectedVehicle.transform.SetParent(null, true);
                selectedVehicle.CancelRecoveryTransport();
            }
            if (towTruck != null) Destroy(towTruck);
            towTruck = null;
            selectedVehicle = null;
            state = TowServiceState.Complete;
            towBlockedDuration = 0f;
            SetStatus(message);
        }

        private GameObject CreateTowTruck(Vector3 position, Quaternion rotation)
        {
            var root = new GameObject("METRO TOW SERVICE - Flatbed");
            root.transform.SetPositionAndRotation(position, rotation);
            CreatePart(root.transform, "TowCab", new Vector3(0f, 1.25f, 1.2f),
                new Vector3(2.05f, 1.45f, 2.2f), new Color(0.78f, 0.66f, 0.12f));
            CreatePart(root.transform, "TowCabGlass", new Vector3(0f, 1.9f, 1.35f),
                new Vector3(1.7f, 0.65f, 1.25f), new Color(0.08f, 0.14f, 0.18f));
            CreatePart(root.transform, "FlatbedDeck", new Vector3(0f, 0.9f, -2.0f),
                new Vector3(2.35f, 0.22f, 4.5f), new Color(0.17f, 0.19f, 0.21f));
            CreatePart(root.transform, "FlatbedRails", new Vector3(0f, 1.12f, -2.0f),
                new Vector3(2.2f, 0.12f, 4.3f), new Color(0.28f, 0.29f, 0.3f));
            CreatePart(root.transform, "FrontWinch", new Vector3(0f, 1.12f, 0.35f),
                new Vector3(0.35f, 0.3f, 0.35f), new Color(0.08f, 0.08f, 0.08f));
            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "TowTruckWheel";
                wheel.transform.SetParent(root.transform, false);
                wheel.transform.localPosition = new Vector3(side * 1.04f, 0.42f, axle * 1.35f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.68f, 0.18f, 0.68f);
                Destroy(wheel.GetComponent<Collider>());
            }
            return root;
        }

        private static void CreatePart(Transform parent, string name, Vector3 localPosition,
            Vector3 localScale, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            var renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = color;
                renderer.sharedMaterial = material;
            }
            Destroy(part.GetComponent<Collider>());
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void SetStatus(string message)
        {
            if (status != null) status.text = message;
        }

        private void RefreshHud()
        {
            if (heading != null) heading.text = "ROADSIDE RECOVERY";
            if (details != null)
                details.text = state == TowServiceState.Idle || state == TowServiceState.Complete
                    ? (selectedVehicle != null ? "Stopped vehicle nearby. Request a flatbed tow unit." :
                        "No eligible stopped vehicle nearby.")
                    : "A recovery unit is attending the vehicle and transporting it to the depot.";
            if (requestButton != null)
            {
                Text label = requestButton.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = state == TowServiceState.Idle || state == TowServiceState.Complete
                        ? "REQUEST TOW" : "TOW REQUESTED";
            }
            if (panel != null && state != TowServiceState.Idle && state != TowServiceState.Complete)
                panel.SetActive(true);
        }
    }
}
