using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Navigation;
using MetroPolice.Vehicles;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Rigidbody-based waypoint traffic prototype. Waypoints define one lane and
    /// its turn path; stop-line markers make the vehicle obey its approach signal.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CivilianRoadTrafficAI : MonoBehaviour
    {
        [Header("Lane route")]
        [SerializeField] private List<Transform> waypoints = new List<Transform>();
        [SerializeField] private bool loopRoute = true;
        [SerializeField, Min(1f)] private float cruiseSpeed = 11f;
        [SerializeField, Min(0.1f)] private float acceleration = 4f;
        [SerializeField, Min(0.5f)] private float waypointReachDistance = 3f;
        [SerializeField, Min(30f)] private float turnSpeedDegrees = 100f;

        [Header("Intersection approach")]
        [SerializeField, Min(1f)] private float tightTurnSpeed = 4.5f;
        [SerializeField, Min(1f)] private float broadTurnSpeed = 7.5f;
        [SerializeField, Range(10f, 90f)] private float turnSlowdownAngle = 25f;
        [SerializeField, Min(0f)] private float cornerBrakingBuffer = 1.5f;


        [Header("Traffic control")]
        [SerializeField] private LayerMask stopLineLayer = ~0;
        [SerializeField, Min(2f)] private float signalLookAhead = 22f;
        [SerializeField, Min(1f)] private float stoppingDistance = 4f;
        [SerializeField, Min(0f)] private float yellowCautionDistance = 9f;
        [SerializeField] private Light[] brakeLights;

        private Rigidbody body;
        private int waypointIndex;
        private float currentSpeed;
        private bool stoppedForSignal;
        private bool routeFinished;
        private bool beingRecovered;
        private bool recoveryEligible;
        private bool disabledForRecovery;
        private TrafficStopLine[] cachedStopLines;
        private static readonly List<CivilianRoadTrafficAI> ActiveVehicles = new List<CivilianRoadTrafficAI>(64);
        private static readonly Dictionary<Vector3Int, int> LastMergeWinners =
            new Dictionary<Vector3Int, int>();
        private static readonly RaycastHit[] ObstacleHits = new RaycastHit[16];
        [Header("Road closure detours")]
        [SerializeField] private RoadNavigationGraph roadGraph;
        [SerializeField, Range(0f, 3f)] private float detourLaneOffset = 1.5f;
        private Transform detourRoot;
        private int lastAttemptedClosureRevision = -1;
        private bool detouringAroundClosure;
        private readonly List<Transform> preDetourWaypoints = new List<Transform>();
        private bool preDetourLoopRoute;

        [Header("Police traffic-stop response")]
        [SerializeField, Range(0f, 1f)] private float policeComplianceChance = 0.9f;
        [SerializeField, Min(2f)] private float pullOverForwardDistance = 10f;
        [SerializeField, Min(1f)] private float pullOverLateralDistance = 3.2f;
        [SerializeField, Min(0.5f)] private float pullOverReachDistance = 2f;
        private readonly List<Transform> preStopWaypoints = new List<Transform>();
        private bool preStopLoopRoute;
        private bool refusedPoliceStop;
        private Transform policePullOverRoot;
        private bool pullingOverForPolice;
        private bool stoppedForPolice;
        private bool hasReceivedPoliceSignal;

        [Header("Emergency vehicle yielding")]
        [SerializeField, Min(1f)] private float emergencyYieldLateralOffset = 3.4f;
        [SerializeField, Min(1f)] private float emergencyYieldForwardOffset = 8f;
        [SerializeField, Min(0.5f)] private float emergencyYieldClearanceTime = 2f;
        private bool yieldingForEmergency;
        private float emergencyYieldReleaseTime;
        private Transform emergencyYieldRoot;
        private readonly List<Transform> preEmergencyYieldWaypoints = new List<Transform>();
        private bool preEmergencyYieldLoopRoute;

        [Header("Vehicle following")]
        [SerializeField, Min(1f)] private float minimumFollowingGap = 5f;
        [SerializeField, Min(0.2f)] private float timeHeadway = 1.25f;
        [SerializeField, Min(0.5f)] private float laneDetectionHalfWidth = 1.8f;
        [SerializeField, Min(2f)] private float policeSlowdownDistance = 24f;
        [SerializeField, Min(0.5f)] private float policeCrawlSpeed = 3f;
        [SerializeField, Min(1f)] private float policeStopDistance = 4f;
        [Header("Pursuit escape routing")]
        [SerializeField, Min(20f)] private float fleeRouteMinimumDistance = 100f;
        [SerializeField, Range(1, 32)] private int fleeRouteAttempts = 12;
        [SerializeField, Min(0f)] private float fleeLaneOffset = 1.8f;
        [SerializeField, Min(3f)] private float fleeRouteRefreshInterval = 10f;
        private float nextFleeRouteRefreshTime;
        private int lastFleeClosureRevision = -1;
        private Transform fleeRouteRoot;

        [Header("Lane changes")]
        [SerializeField, Min(1f)] private float laneChangeLookAhead = 8f;
        [SerializeField, Min(1f)] private float laneChangeTriggerGap = 22f;
        [SerializeField, Min(0.5f)] private float laneChangeCooldown = 7f;
        [SerializeField, Min(5f)] private float laneChangeTransitionDistance = 22f;
        [SerializeField, Min(5f)] private float laneChangeIntersectionClearance = 30f;
        [SerializeField] private Vector3 laneChangeClearanceHalfExtents = new Vector3(1.05f, 0.55f, 3.4f);
        private float nextLaneChangeTime;
        private static readonly Collider[] LaneChangeHits = new Collider[24];

        public float CurrentSpeed => currentSpeed;
        public bool IsStoppedForSignal => stoppedForSignal;
        public bool IsPulledOverForPolice => stoppedForPolice;
        public bool IsRouteFinished => routeFinished && !stoppedForPolice && !beingRecovered && !recoveryEligible;
        public bool IsBeingRecovered => beingRecovered;
        public bool CanBeRecovered => recoveryEligible || stoppedForPolice;
        public bool HasRefusedPoliceStop => refusedPoliceStop;

        public void ReceiveEmergencyPassageSignal(Vector3 policePosition, Vector3 policeForward)
        {
            if (body == null || refusedPoliceStop || pullingOverForPolice ||
                stoppedForPolice || waypoints == null || waypoints.Count < 2)
                return;

            Vector3 forward = body.rotation * Vector3.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 toPolice = policePosition - body.position;
            toPolice.y = 0f;
            float distance = toPolice.magnitude;
            if (distance < 0.1f) return;
            float longitudinal = Vector3.Dot(toPolice / distance, forward);

            if (yieldingForEmergency)
            {
                // Resume once the emergency vehicle has passed the yielding car.
                if (longitudinal > 0.15f)
                    EndEmergencyYield();
                else
                    emergencyYieldReleaseTime = Time.time + emergencyYieldClearanceTime;
                return;
            }
            if (routeFinished) return;

            // Only yield to an emergency vehicle approaching from behind in
            // approximately the same direction; do not react to unrelated sirens.
            Vector3 emergencyHeading = policeForward;
            emergencyHeading.y = 0f;
            if (distance > 50f || longitudinal > -0.15f ||
                Vector3.Dot(emergencyHeading.normalized, forward) < 0.55f)
                return;

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            float safeLateralOffset = 1.0f;
            if (waypointIndex >= 0 && waypointIndex < waypoints.Count &&
                waypoints[waypointIndex] != null)
            {
                RoadLaneWaypointData lane = waypoints[waypointIndex]
                    .GetComponent<RoadLaneWaypointData>();
                if (lane != null && lane.IsValid)
                {
                    float roadEdge = lane.RoadWidth * 0.5f;
                    float currentOffset = lane.GetLaneOffset(lane.LaneIndex);
                    float available = roadEdge - currentOffset - 1.15f;
                    // If there is no shoulder room, stop smoothly in the current lane.
                    // Never force a vehicle across the centre line to yield.
                    safeLateralOffset = Mathf.Max(0f,
                        Mathf.Min(emergencyYieldLateralOffset, available));
                }
            }
            Vector3 pullOver = body.position;
            bool foundClearShoulder = false;
            // Try progressively smaller rightward offsets. If the shoulder is
            // occupied, prefer a modest in-lane move over clipping another car.
            for (int attempt = 0; safeLateralOffset >= 0.5f && attempt < 4; attempt++)
            {
                float lateral = safeLateralOffset * (1f - attempt * 0.2f);
                Vector3 candidate = body.position + forward * emergencyYieldForwardOffset +
                    right * lateral;
                int clearanceCount = Physics.OverlapBoxNonAlloc(
                    candidate + Vector3.up * 0.8f, laneChangeClearanceHalfExtents,
                    LaneChangeHits, body.rotation, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = clearanceCount >= LaneChangeHits.Length;
                for (int i = 0; i < clearanceCount; i++)
                {
                    Collider hit = LaneChangeHits[i];
                    LaneChangeHits[i] = null;
                    if (hit == null || hit.transform == transform ||
                        hit.transform.IsChildOf(transform)) continue;
                    if (hit.bounds.max.y < body.position.y - 0.1f) continue;
                    blocked = true;
                }
                if (blocked) continue;
                pullOver = candidate;
                foundClearShoulder = true;
                break;
            }

            // A shoulder is usable only when an offset candidate passed clearance.
            // Otherwise both route points stay ahead of the vehicle in its current lane.
            bool usingShoulder = foundClearShoulder;
            if (!usingShoulder)
                pullOver = body.position + forward * 2f;

            preEmergencyYieldWaypoints.Clear();
            preEmergencyYieldWaypoints.AddRange(waypoints);
            preEmergencyYieldLoopRoute = loopRoute;
            if (emergencyYieldRoot != null) Destroy(emergencyYieldRoot.gameObject);
            emergencyYieldRoot = new GameObject("Emergency_Passage_Yield_Route").transform;

            GameObject approach = new GameObject("YieldApproach");
            approach.transform.SetParent(emergencyYieldRoot, false);
            float approachDistance = usingShoulder ? 3f : 1f;
            approach.transform.position = body.position + forward * approachDistance;
            GameObject shoulder = new GameObject("YieldShoulder");
            shoulder.transform.SetParent(emergencyYieldRoot, false);
            shoulder.transform.position = pullOver;

            yieldingForEmergency = true;
            emergencyYieldReleaseTime = Time.time + emergencyYieldClearanceTime;
            SetRoute(new Transform[] { approach.transform, shoulder.transform }, false);
        }

        private void EndEmergencyYield()
        {
            if (!yieldingForEmergency || preEmergencyYieldWaypoints.Count < 2) return;
            waypoints.Clear();
            waypoints.AddRange(preEmergencyYieldWaypoints);
            int nearestIndex = 0;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) continue;
                float distance = (waypoints[i].position - body.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }
            if (waypoints[nearestIndex] == null) return;
            Vector3 rejoinPosition = waypoints[nearestIndex].position;
            int rejoinHits = Physics.OverlapBoxNonAlloc(
                rejoinPosition + Vector3.up * 0.8f, laneChangeClearanceHalfExtents,
                LaneChangeHits, body.rotation, ~0, QueryTriggerInteraction.Ignore);
            bool rejoinBlocked = rejoinHits >= LaneChangeHits.Length;
            for (int i = 0; i < rejoinHits; i++)
            {
                Collider hit = LaneChangeHits[i];
                LaneChangeHits[i] = null;
                if (hit == null || hit.transform == transform ||
                    hit.transform.IsChildOf(transform)) continue;
                if (hit.bounds.max.y < body.position.y - 0.1f) continue;
                rejoinBlocked = true;
            }
            if (rejoinBlocked)
            {
                emergencyYieldReleaseTime = Time.time + 0.5f;
                return;
            }

            waypointIndex = nearestIndex;
            loopRoute = preEmergencyYieldLoopRoute;
            routeFinished = false;
            currentSpeed = 0f;
            yieldingForEmergency = false;
            preEmergencyYieldWaypoints.Clear();
            if (emergencyYieldRoot != null)
            {
                Destroy(emergencyYieldRoot.gameObject);
                emergencyYieldRoot = null;
            }
        }

        public void ReceivePoliceSignal(bool emergencyLightsOn, bool sirenOn)
        {
            if ((!emergencyLightsOn && !sirenOn) || hasReceivedPoliceSignal ||
                pullingOverForPolice || stoppedForPolice || routeFinished ||
                waypoints == null || waypoints.Count < 2) return;

            hasReceivedPoliceSignal = true;
            if (Random.value > policeComplianceChance)
            {
                refusedPoliceStop = true;
                // Select a reachable road-graph escape route. Never send a fleeing
                // vehicle on a straight line through buildings or closed roads.
                TryBeginFleeRoute();
                return;
            }

            Vector3 forward = body != null ? body.rotation * Vector3.forward : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) return;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 pullOver = body.position + forward * pullOverForwardDistance +
                right * pullOverLateralDistance;

            preStopWaypoints.Clear();
            preStopWaypoints.AddRange(waypoints);
            preStopLoopRoute = loopRoute;
            refusedPoliceStop = false;

            if (policePullOverRoot != null) Destroy(policePullOverRoot.gameObject);
            policePullOverRoot = new GameObject("Police_Traffic_Stop_Route").transform;
            GameObject approach = new GameObject("PullOverApproach");
            approach.transform.SetParent(policePullOverRoot, false);
            approach.transform.position = body.position + forward * 5f;
            GameObject shoulder = new GameObject("PullOverPosition");
            shoulder.transform.SetParent(policePullOverRoot, false);
            shoulder.transform.position = pullOver;

            SetRoute(new Transform[] { approach.transform, shoulder.transform }, false);
            pullingOverForPolice = true;
        }

        private bool TryBeginFleeRoute()
        {
            // Throttle failed searches too; a missing route must not trigger a graph search every physics tick.
            lastFleeClosureRevision = RoadClosureBarrier.Revision;
            nextFleeRouteRefreshTime = Time.time + fleeRouteRefreshInterval;
            if (roadGraph == null || body == null || roadGraph.NodeCount < 2)
                return false;

            List<Vector3> route = new List<Vector3>();
            List<Vector3> selectedRoute = null;
            float bestEscapeScore = float.NegativeInfinity;
            float minimumDistanceSqr = fleeRouteMinimumDistance * fleeRouteMinimumDistance;
            Vector3 pursuerPosition = body.position - body.rotation * Vector3.forward * 100f;
            float nearestPatrolDistance = float.PositiveInfinity;
            IReadOnlyList<PoliceVehicleController> patrols =
                PoliceVehicleController.ActivePatrolVehicles;
            for (int i = 0; i < patrols.Count; i++)
            {
                PoliceVehicleController patrol = patrols[i];
                if (patrol == null || !patrol.isActiveAndEnabled) continue;
                float distance = (patrol.transform.position - body.position).sqrMagnitude;
                if (distance < nearestPatrolDistance)
                {
                    nearestPatrolDistance = distance;
                    pursuerPosition = patrol.transform.position;
                }
            }

            // Evaluate several reachable destinations instead of accepting the
            // first random node. Prefer longer escapes that end in connected
            // streets and increase separation from the pursuing patrol.
            for (int attempt = 0; attempt < fleeRouteAttempts; attempt++)
            {
                int nodeIndex = Random.Range(0, roadGraph.NodeCount);
                if (!roadGraph.TryGetNodePosition(nodeIndex, out Vector3 destination))
                    continue;
                if ((destination - body.position).sqrMagnitude < minimumDistanceSqr)
                    continue;

                route.Clear();
                if (!roadGraph.TryFindRouteAvoidingClosures(body.position, destination, route) ||
                    route.Count < 3)
                    continue;

                float routeLength = 0f;
                for (int i = 1; i < route.Count; i++)
                    routeLength += Vector3.Distance(route[i - 1], route[i]);
                int connectivity = roadGraph.GetNodeConnections(nodeIndex).Count;
                float separationGain = Vector3.Distance(destination, pursuerPosition);
                float escapeScore = separationGain * 0.8f +
                    routeLength * 0.35f + connectivity * 12f +
                    Random.Range(0f, 8f);
                if (escapeScore <= bestEscapeScore) continue;
                bestEscapeScore = escapeScore;
                selectedRoute = new List<Vector3>(route);
            }

            if (selectedRoute == null) return false;

            if (fleeRouteRoot != null) Destroy(fleeRouteRoot.gameObject);
            fleeRouteRoot = new GameObject("Pursuit_Escape_Route").transform;
            fleeRouteRoot.SetParent(roadGraph.transform, true);
            List<Transform> points = new List<Transform>(selectedRoute.Count);

            for (int i = 0; i < selectedRoute.Count; i++)
            {
                Vector3 position = selectedRoute[i];
                if (i > 0)
                {
                    Vector3 tangent;
                    if (i < selectedRoute.Count - 1)
                        tangent = selectedRoute[i + 1] - selectedRoute[i - 1];
                    else
                        tangent = selectedRoute[i] - selectedRoute[i - 1];
                    tangent.y = 0f;
                    if (tangent.sqrMagnitude > 0.001f)
                        position += Vector3.Cross(Vector3.up, tangent.normalized) * fleeLaneOffset;
                }

                GameObject point = new GameObject("EscapePoint_" + i.ToString("D2"));
                point.transform.SetParent(fleeRouteRoot, false);
                point.transform.position = position;
                points.Add(point.transform);
            }

            SetRoute(points, false);
            lastFleeClosureRevision = RoadClosureBarrier.Revision;
            nextFleeRouteRefreshTime = Time.time + fleeRouteRefreshInterval;
            return true;
        }

        public void ResumeFromPoliceTrafficStop()
        {
            if (!stoppedForPolice || preStopWaypoints.Count < 2) return;
            waypoints.Clear();
            waypoints.AddRange(preStopWaypoints);
            int nearestIndex = 0;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) continue;
                float distance = (waypoints[i].position - body.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }
            waypointIndex = nearestIndex;
            loopRoute = preStopLoopRoute;
            routeFinished = false;
            currentSpeed = 0f;
            stoppedForPolice = false;
            pullingOverForPolice = false;
            SetBrakeLights(false);
            hasReceivedPoliceSignal = false;
            refusedPoliceStop = false;
            preStopWaypoints.Clear();
            if (policePullOverRoot != null)
            {
                Destroy(policePullOverRoot.gameObject);
                policePullOverRoot = null;
            }
        }

        public void MarkDisabledForRecovery()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            recoveryEligible = true;
            disabledForRecovery = true;
            routeFinished = true;
            stoppedForPolice = false;
            currentSpeed = 0f;
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        public void ClearRecoveryEligibility()
        {
            recoveryEligible = false;
            disabledForRecovery = false;
            routeFinished = false;
        }

        public bool BeginRecoveryTransport()
        {
            if (beingRecovered || body == null) return false;
            beingRecovered = true;
            currentSpeed = 0f;
            stoppedForSignal = false;
            pullingOverForPolice = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            return true;
        }

        public void CancelRecoveryTransport()
        {
            if (!beingRecovered) return;
            beingRecovered = false;
            currentSpeed = 0f;
            if (body != null) body.isKinematic = false;
            if (stoppedForPolice && preStopWaypoints.Count >= 2)
            {
                ResumeFromPoliceTrafficStop();
                return;
            }
            routeFinished = disabledForRecovery;
        }

        public void CompleteRecoveryTransport()
        {
            beingRecovered = false;
            routeFinished = true;
            stoppedForPolice = false;
            recoveryEligible = false;
            disabledForRecovery = false;
            if (body != null) body.isKinematic = true;
        }

        public void SetRoadGraph(RoadNavigationGraph graph)
        {
            roadGraph = graph;
        }

        private void OnEnable()
        {
            if (!ActiveVehicles.Contains(this)) ActiveVehicles.Add(this);
        }

        private void OnDisable()
        {
            ActiveVehicles.Remove(this);
        }

        private void OnDestroy()
        {
            if (fleeRouteRoot != null)
                Destroy(fleeRouteRoot.gameObject);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            RefreshStopLines();
        }

        private void FixedUpdate()
        {
            if (beingRecovered) return;
            if (refusedPoliceStop && !routeFinished && roadGraph != null &&
                (Time.time >= nextFleeRouteRefreshTime ||
                 lastFleeClosureRevision != RoadClosureBarrier.Revision))
                TryBeginFleeRoute();
            if (yieldingForEmergency && Time.time >= emergencyYieldReleaseTime)
                EndEmergencyYield();
            if (routeFinished)
            {
                currentSpeed = 0f;
                detouringAroundClosure = false;
                SetBrakeLights(stoppedForPolice);
                return;
            }
            if (waypoints == null || waypoints.Count == 0) return;
            AdvanceWaypointIfReached();
            if (routeFinished) return;

            bool blockedByObstacle = !detouringAroundClosure && IsBlockedByStaticObstacle();
            // Static obstructions trigger a safe stop. Only explicit road closures
            // are passed to the graph's closure-aware detour planner.
            bool mustStop = ShouldStopAtSignal() || blockedByObstacle;
            // Finish the active detour before restoring the original route. A
            // barrier revision change must not strand the vehicle on detour points.
            bool blockedByClosure = !detouringAroundClosure && IsBlockedByRoadClosure();
            if (blockedByClosure && lastAttemptedClosureRevision != RoadClosureBarrier.Revision)
            {
                lastAttemptedClosureRevision = RoadClosureBarrier.Revision;
                if (TryRerouteAroundClosure()) return;
            }
            if (RoadClosureBarrier.ActiveBarriers.Count == 0 && !detouringAroundClosure)
                lastAttemptedClosureRevision = -1;
            if (!mustStop && !blockedByClosure && !detouringAroundClosure &&
                !pullingOverForPolice)
                TryChangeLaneForSlowerTraffic();

            float targetSpeed = mustStop || blockedByClosure ? 0f : GetFollowingSpeedLimit();
            if (!mustStop && !blockedByClosure)
                targetSpeed = Mathf.Min(targetSpeed, GetMergeYieldSpeedLimit());
            if (!mustStop && !blockedByClosure)
                targetSpeed = Mathf.Min(targetSpeed, GetUncontrolledIntersectionYieldSpeedLimit());
            if (!mustStop && !blockedByClosure)
                targetSpeed = Mathf.Min(targetSpeed, GetIntersectionApproachSpeedLimit());
            bool followingBrake = targetSpeed < cruiseSpeed - 0.1f;
            float rate = targetSpeed < currentSpeed ? acceleration * 3f : acceleration;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);
            stoppedForSignal = mustStop && currentSpeed <= 0.15f;
            SetBrakeLights(mustStop || blockedByClosure || followingBrake);

            if (currentSpeed <= 0.01f) return;
            Transform target = waypoints[waypointIndex];
            if (target == null) return;

            Vector3 direction = target.position - body.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;
            Quaternion desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
            Quaternion rotation = Quaternion.RotateTowards(body.rotation, desired,
                turnSpeedDegrees * Time.fixedDeltaTime);
            body.MoveRotation(rotation);
            body.MovePosition(body.position + body.rotation * Vector3.forward *
                (currentSpeed * Time.fixedDeltaTime));
        }

        private void AdvanceWaypointIfReached()
        {
            Transform target = waypoints[waypointIndex];
            float reachDistance = pullingOverForPolice ? pullOverReachDistance : waypointReachDistance;
            if (target == null || Vector3.Distance(body.position, target.position) > reachDistance)
                return;

            int next = waypointIndex + 1;
            if (next >= waypoints.Count)
            {
                if (!loopRoute)
                {
                    currentSpeed = 0f;
                    if (pullingOverForPolice)
                    {
                        pullingOverForPolice = false;
                        stoppedForPolice = true;
                        recoveryEligible = true;
                        routeFinished = true;
                        SetBrakeLights(true);
                        return;
                    }
                    if (detouringAroundClosure && RestoreOriginalRouteAfterDetour()) return;
                    // Keep a fleeing suspect moving by selecting another connected
                    // road segment when the current escape leg is exhausted.
                    if (refusedPoliceStop && TryBeginFleeRoute()) return;
                    routeFinished = true;
                    return;
                }
                next = 0;
            }
            waypointIndex = next;
        }



        private bool TryRerouteAroundClosure()
        {
            if (roadGraph == null || waypoints == null || waypoints.Count == 0) return false;
            Transform destinationTransform = waypoints[waypoints.Count - 1];
            if (destinationTransform == null) return false;

            List<Vector3> route = new List<Vector3>();
            if (!roadGraph.TryFindRouteAvoidingClosures(body.position,
                destinationTransform.position, route) || route.Count < 2)
                return false;

            // Keep the authored route so traffic can rejoin it after clearing the closure.
            if (!detouringAroundClosure)
            {
                preDetourWaypoints.Clear();
                preDetourWaypoints.AddRange(waypoints);
                preDetourLoopRoute = loopRoute;
            }

            if (detourRoot != null) Destroy(detourRoot.gameObject);
            detourRoot = new GameObject("Traffic_Detour_Route").transform;
            for (int i = 0; i < route.Count; i++)
            {
                GameObject point = new GameObject("DetourPoint_" + i.ToString("D2"));
                point.transform.SetParent(detourRoot, false);
                point.transform.position = route[i];
            }

            List<Transform> detourPoints = new List<Transform>();
            for (int i = 0; i < detourRoot.childCount; i++)
                detourPoints.Add(detourRoot.GetChild(i));
            for (int i = 1; i < detourPoints.Count - 1; i++)
            {
                Vector3 direction = detourPoints[i + 1].position - detourPoints[i - 1].position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f)
                    detourPoints[i].position += Vector3.Cross(Vector3.up, direction.normalized) * detourLaneOffset;
            }
            SetRoute(detourPoints, false);
            detouringAroundClosure = true;
            return true;
        }

        private bool RestoreOriginalRouteAfterDetour()
        {
            if (preDetourWaypoints.Count < 2) return false;

            int nearestIndex = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < preDetourWaypoints.Count; i++)
            {
                Transform point = preDetourWaypoints[i];
                if (point == null) continue;
                float distance = (point.position - body.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }
            if (nearestIndex < 0) return false;

            List<Transform> restoredRoute = new List<Transform>();
            for (int i = 0; i < preDetourWaypoints.Count; i++)
                if (preDetourWaypoints[i] != null) restoredRoute.Add(preDetourWaypoints[i]);
            if (restoredRoute.Count < 2) return false;

            waypoints.Clear();
            waypoints.AddRange(restoredRoute);
            waypointIndex = Mathf.Clamp(nearestIndex, 0, waypoints.Count - 1);
            loopRoute = preDetourLoopRoute;
            routeFinished = false;
            detouringAroundClosure = false;
            preDetourWaypoints.Clear();
            if (detourRoot != null)
            {
                Destroy(detourRoot.gameObject);
                detourRoot = null;
            }
            return true;
        }

        private bool IsBlockedByRoadClosure()
        {
            Vector3 forward = body.rotation * Vector3.forward;
            Vector3 position = body.position;
            IReadOnlyList<RoadClosureBarrier> barriers = RoadClosureBarrier.ActiveBarriers;
            for (int i = 0; i < barriers.Count; i++)
            {
                RoadClosureBarrier barrier = barriers[i];
                if (barrier == null || !barrier.isActiveAndEnabled) continue;

                Vector3 offset = barrier.transform.position - position;
                float distance = offset.magnitude;
                if (distance < 0.1f || distance > barrier.DetectionDistance) continue;
                float longitudinal = Vector3.Dot(offset, forward);
                if (longitudinal <= 0f || longitudinal > barrier.DetectionDistance) continue;

                Vector3 lateral = offset - forward * longitudinal;
                float vehicleHalfWidth = 1.1f;
                if (lateral.magnitude > barrier.TrafficDetectionRadius + vehicleHalfWidth) continue;

                float safeStopDistance = stoppingDistance +
                    currentSpeed * currentSpeed / (2f * Mathf.Max(0.5f, acceleration * 2.5f));
                if (longitudinal <= safeStopDistance + 1.5f) return true;
            }
            return false;
        }

        private float GetIntersectionApproachSpeedLimit()
        {
            if (waypoints == null || waypoints.Count < 2 ||
                waypointIndex < 0 || waypointIndex >= waypoints.Count)
                return cruiseSpeed;

            Transform corner = waypoints[waypointIndex];
            if (corner == null) return cruiseSpeed;

            int nextIndex = waypointIndex + 1;
            if (nextIndex >= waypoints.Count)
            {
                if (!loopRoute) return cruiseSpeed;
                nextIndex = 0;
            }

            Transform next = waypoints[nextIndex];
            if (next == null) return cruiseSpeed;

            Vector3 incoming = corner.position - body.position;
            Vector3 outgoing = next.position - corner.position;
            incoming.y = 0f;
            outgoing.y = 0f;
            if (incoming.sqrMagnitude < 0.01f || outgoing.sqrMagnitude < 0.01f)
                return cruiseSpeed;

            float turnAngle = Vector3.Angle(incoming, outgoing);
            if (turnAngle < turnSlowdownAngle) return cruiseSpeed;

            float cornerT = Mathf.InverseLerp(turnSlowdownAngle, 90f, turnAngle);
            float safeCornerSpeed = Mathf.Lerp(broadTurnSpeed, tightTurnSpeed, cornerT);
            float distanceToCorner = Mathf.Max(0f, incoming.magnitude - cornerBrakingBuffer);
            float deceleration = Mathf.Max(0.5f, acceleration * 2.2f);
            // Kinematic braking envelope: slow before the waypoint instead of
            // attempting to rotate a full-speed vehicle at the intersection.
            float approachLimit = Mathf.Sqrt(safeCornerSpeed * safeCornerSpeed +
                2f * deceleration * distanceToCorner);
            return Mathf.Min(cruiseSpeed, approachLimit);
        }

        private float GetUncontrolledIntersectionYieldSpeedLimit()
        {
            if (waypoints == null || waypointIndex < 0 || waypointIndex >= waypoints.Count)
                return cruiseSpeed;

            Transform intersection = null;
            RoadTurnDirection ownTurn = RoadTurnDirection.Straight;
            float ownDistance = 0f;
            Vector3 previous = body.position;
            for (int i = waypointIndex; i < waypoints.Count && ownDistance <= 22f; i++)
            {
                Transform point = waypoints[i];
                if (point == null) continue;
                ownDistance += Vector3.Distance(previous, point.position);
                previous = point.position;
                RoadLaneWaypointData lane = point.GetComponent<RoadLaneWaypointData>();
                if (lane != null && lane.IsIntersection)
                {
                    intersection = point;
                    ownTurn = lane.TurnDirection;
                    break;
                }
            }
            if (intersection == null || ownDistance > 22f) return cruiseSpeed;

            if (cachedStopLines == null) RefreshStopLines();
            for (int i = 0; i < cachedStopLines.Length; i++)
            {
                TrafficStopLine line = cachedStopLines[i];
                if (line == null || line.Signal == null || !line.MatchesTurn(ownTurn))
                    continue;
                Vector3 toLine = line.transform.position - body.position;
                if (Vector3.Dot(body.rotation * Vector3.forward,
                    line.ApproachDirection) < 0.5f) continue;
                if (toLine.magnitude <= Mathf.Min(signalLookAhead, line.DetectionRadius))
                    return cruiseSpeed;
            }

            Vector3 ownForward = body.rotation * Vector3.forward;
            Vector3 ownRight = body.rotation * Vector3.right;
            bool mustYield = false;
            for (int i = 0; i < ActiveVehicles.Count; i++)
            {
                CivilianRoadTrafficAI other = ActiveVehicles[i];
                if (other == null || other == this || !other.isActiveAndEnabled ||
                    other.body == null || other.waypoints == null) continue;

                Transform otherIntersection = null;
                RoadTurnDirection otherTurn = RoadTurnDirection.Straight;
                float otherDistance = 0f;
                Vector3 otherPrevious = other.body.position;
                for (int j = other.waypointIndex;
                    j < other.waypoints.Count && otherDistance <= 22f; j++)
                {
                    Transform otherPoint = other.waypoints[j];
                    if (otherPoint == null) continue;
                    otherDistance += Vector3.Distance(otherPrevious, otherPoint.position);
                    otherPrevious = otherPoint.position;
                    RoadLaneWaypointData otherLane = otherPoint.GetComponent<RoadLaneWaypointData>();
                    if (otherLane != null && otherLane.IsIntersection)
                    {
                        otherIntersection = otherPoint;
                        otherTurn = otherLane.TurnDirection;
                        break;
                    }
                }

                bool approachingSameIntersection = otherIntersection != null &&
                    otherDistance <= 22f &&
                    Vector3.Distance(otherIntersection.position, intersection.position) <= 9f;
                bool occupyingIntersection =
                    Vector3.Distance(other.body.position, intersection.position) <= 6f;
                if (!approachingSameIntersection && !occupyingIntersection) continue;
                if (occupyingIntersection && !approachingSameIntersection)
                    otherDistance = 0f;

                Vector3 toOther = other.body.position - body.position;
                bool vehicleOnRight = Vector3.Dot(toOther, ownRight) > 0f;
                Vector3 otherForward = other.body.rotation * Vector3.forward;
                bool opposingApproach = Vector3.Dot(ownForward, otherForward) < -0.5f;
                bool yieldToOpposingStraight = ownTurn == RoadTurnDirection.Left &&
                    opposingApproach && otherTurn == RoadTurnDirection.Straight;

                if (otherDistance < ownDistance - 2f ||
                    (Mathf.Abs(otherDistance - ownDistance) <= 2f &&
                     (vehicleOnRight || yieldToOpposingStraight)))
                {
                    mustYield = true;
                    break;
                }
            }

            if (!mustYield) return cruiseSpeed;
            if (ownDistance <= 4.5f) return 0f;
            return Mathf.Lerp(2f, 4f, Mathf.InverseLerp(4.5f, 22f, ownDistance));
        }

        private float GetMergeYieldSpeedLimit()
        {
            if (waypoints == null || waypointIndex < 0 || waypointIndex >= waypoints.Count)
                return cruiseSpeed;

            Transform mergePoint = null;
            float ownDistance = 0f;
            Vector3 previous = body.position;
            for (int i = waypointIndex; i < waypoints.Count; i++)
            {
                Transform point = waypoints[i];
                if (point == null) continue;
                ownDistance += Vector3.Distance(previous, point.position);
                previous = point.position;
                RoadLaneWaypointData lane = point.GetComponent<RoadLaneWaypointData>();
                if (lane != null && lane.IsMerge)
                {
                    mergePoint = point;
                    break;
                }
                if (ownDistance > 35f) break;
            }

            if (mergePoint == null || ownDistance > 35f) return cruiseSpeed;
            RoadLaneWaypointData mergeData = mergePoint.GetComponent<RoadLaneWaypointData>();
            if (mergeData != null && mergeData.IsIntersection)
                return cruiseSpeed; // Signal/right-of-way logic owns junction conflicts.
            Vector3Int mergeKey = mergeData != null && mergeData.NodeIndex >= 0
                ? new Vector3Int(mergeData.NodeIndex, 0, 0)
                : new Vector3Int(Mathf.RoundToInt(mergePoint.position.x / 10f),
                    Mathf.RoundToInt(mergePoint.position.y / 5f),
                    Mathf.RoundToInt(mergePoint.position.z / 10f));

            Vector3 forward = body.rotation * Vector3.forward;
            bool mustYield = false;
            for (int i = 0; i < ActiveVehicles.Count; i++)
            {
                CivilianRoadTrafficAI other = ActiveVehicles[i];
                if (other == null || other == this || !other.isActiveAndEnabled ||
                    other.body == null) continue;

                float occupyingDistance = Vector3.Distance(other.body.position, mergePoint.position);
                bool occupyingMerge = occupyingDistance <= 6f;
                Vector3 otherForward = other.body.rotation * Vector3.forward;
                if (!occupyingMerge && Vector3.Dot(forward, otherForward) < 0.65f)
                    continue;

                float otherDistance = occupyingMerge ? 0f : float.PositiveInfinity;
                float otherRouteDistance = 0f;
                Vector3 otherPrevious = other.body.position;
                for (int j = other.waypointIndex; !occupyingMerge &&
                    other.waypoints != null && j < other.waypoints.Count &&
                    otherRouteDistance <= 35f; j++)
                {
                    Transform otherPoint = other.waypoints[j];
                    if (otherPoint == null) continue;
                    otherRouteDistance += Vector3.Distance(otherPrevious, otherPoint.position);
                    otherPrevious = otherPoint.position;
                    RoadLaneWaypointData otherLane = otherPoint.GetComponent<RoadLaneWaypointData>();
                    if (otherLane == null) continue;

                    bool sameMerge = mergeData != null && mergeData.NodeIndex >= 0
                        ? otherLane.NodeIndex == mergeData.NodeIndex
                        : Vector3.Distance(otherPoint.position, mergePoint.position) <= 5f;
                    if (!sameMerge) continue;
                    otherDistance = otherRouteDistance;
                    break;
                }

                // A vehicle already occupying the merge mouth has priority even
                // if its route index has advanced beyond the merge waypoint.
                if (otherDistance > 35f) continue;

                if (otherDistance < ownDistance - 2f)
                {
                    mustYield = true;
                    break;
                }

                if (Mathf.Abs(otherDistance - ownDistance) <= 2f)
                {
                    if (LastMergeWinners.TryGetValue(mergeKey, out int lastWinner))
                    {
                        if (lastWinner == other.GetInstanceID() ||
                            (lastWinner != GetInstanceID() &&
                             lastWinner != other.GetInstanceID() &&
                             other.GetInstanceID() < GetInstanceID()))
                        {
                            mustYield = true;
                            break;
                        }
                    }
                    else if (other.GetInstanceID() < GetInstanceID())
                    {
                        mustYield = true;
                        break;
                    }
                }
            }

            if (!mustYield)
            {
                if (ownDistance <= 5f)
                {
                    LastMergeWinners[mergeKey] = GetInstanceID();
                    if (LastMergeWinners.Count > 256)
                        LastMergeWinners.Clear();
                }
                return cruiseSpeed;
            }

            if (ownDistance <= 5f) return 0f;
            return Mathf.Lerp(1.5f, 3.5f, Mathf.InverseLerp(5f, 35f, ownDistance));
        }

        private float GetFollowingSpeedLimit()
        {
            Vector3 forward = body.rotation * Vector3.forward;
            Vector3 right = body.rotation * Vector3.right;
            float nearestGap = float.PositiveInfinity;
            CivilianRoadTrafficAI lead = null;

            for (int i = 0; i < ActiveVehicles.Count; i++)
            {
                CivilianRoadTrafficAI other = ActiveVehicles[i];
                if (other == null || other == this || !other.isActiveAndEnabled || other.body == null)
                    continue;

                Vector3 offset = other.body.position - body.position;
                float longitudinal = Vector3.Dot(offset, forward);
                if (longitudinal <= 0f || longitudinal >= nearestGap) continue;
                if (Mathf.Abs(Vector3.Dot(offset, right)) > laneDetectionHalfWidth) continue;
                if (Vector3.Dot(forward, other.body.rotation * Vector3.forward) < 0.65f) continue;

                nearestGap = longitudinal;
                lead = other;
            }

            if (lead == null) return GetPoliceAwareSpeedLimit();
            if (nearestGap <= minimumFollowingGap * 0.65f) return 0f;

            float desiredGap = minimumFollowingGap + currentSpeed * timeHeadway;
            float gapSpeed = lead.currentSpeed +
                Mathf.Max(0f, nearestGap - minimumFollowingGap) / Mathf.Max(0.2f, timeHeadway);
            if (nearestGap < desiredGap) gapSpeed = Mathf.Min(gapSpeed, lead.currentSpeed);
            float desiredCruise = cruiseSpeed * (refusedPoliceStop ? refusalSpeedMultiplier : 1f);
            return Mathf.Min(Mathf.Clamp(gapSpeed, 0f, desiredCruise), GetPoliceAwareSpeedLimit());
        }

        private float GetPoliceAwareSpeedLimit()
        {
            float targetSpeed = cruiseSpeed * (refusedPoliceStop ? refusalSpeedMultiplier : 1f);
            // A driver who has refused a lawful stop no longer yields to the
            // patrol vehicle; the pursuit system tracks the resulting escalation.
            if (refusedPoliceStop) return targetSpeed;
            Vector3 forward = body.rotation * Vector3.forward;
            Vector3 right = body.rotation * Vector3.right;
            IReadOnlyList<PoliceVehicleController> patrolVehicles =
                PoliceVehicleController.ActivePatrolVehicles;

            for (int i = 0; i < patrolVehicles.Count; i++)
            {
                PoliceVehicleController patrol = patrolVehicles[i];
                if (patrol == null || !patrol.isActiveAndEnabled) continue;
                Vector3 offset = patrol.transform.position - body.position;
                float longitudinal = Vector3.Dot(offset, forward);
                if (longitudinal <= 0f || longitudinal > policeSlowdownDistance) continue;
                if (Mathf.Abs(Vector3.Dot(offset, right)) > laneDetectionHalfWidth + 2f) continue;

                if (longitudinal <= policeStopDistance) return 0f;
                float speedCap = policeCrawlSpeed;
                if (patrol.IsSirenOn || patrol.AreEmergencyLightsOn)
                    speedCap = Mathf.Min(speedCap, 2f);
                float blend = Mathf.InverseLerp(policeStopDistance, policeSlowdownDistance, longitudinal);
                targetSpeed = Mathf.Min(targetSpeed, Mathf.Lerp(speedCap, cruiseSpeed, blend));
            }
            return targetSpeed;
        }

        public void SetCruiseSpeed(float metresPerSecond)
        {
            cruiseSpeed = Mathf.Clamp(metresPerSecond, 2f, 35f);
        }

        private bool TryChangeLaneForSlowerTraffic()
        {
            if (Time.time < nextLaneChangeTime || waypoints == null ||
                waypointIndex < 0 || waypointIndex >= waypoints.Count)
                return false;

            Transform currentWaypoint = waypoints[waypointIndex];
            RoadLaneWaypointData laneData = currentWaypoint != null
                ? currentWaypoint.GetComponent<RoadLaneWaypointData>() : null;
            if (laneData == null || !laneData.IsValid || laneData.IsIntersection ||
                !laneData.TryGetAdjacentLane(out int adjacentLane))
                return false;

            // Do not initiate a lane change when an intersection is approaching.
            // Junction lane connectivity and turn-specific lane arrows are not
            // authored yet, so staying in lane is safer than guessing.
            float distanceToIntersection = 0f;
            Transform previousPoint = null;
            for (int i = waypointIndex; i < waypoints.Count; i++)
            {
                Transform point = waypoints[i];
                if (point == null) continue;
                distanceToIntersection += previousPoint == null
                    ? Vector3.Distance(body.position, point.position)
                    : Vector3.Distance(previousPoint.position, point.position);
                RoadLaneWaypointData pointLane = point.GetComponent<RoadLaneWaypointData>();
                if (pointLane != null && pointLane.IsIntersection &&
                    distanceToIntersection <= laneChangeIntersectionClearance)
                    return false;
                if (distanceToIntersection > laneChangeIntersectionClearance) break;
                previousPoint = point;
            }

            // Only pass on a continuous section with matching lane topology.
            float referenceWidth = laneData.RoadWidth;
            int referenceLaneCount = laneData.LaneCount;
            bool referenceOneWay = laneData.OneWay;
            float checkedDistance = 0f;
            previousPoint = null;
            for (int i = waypointIndex; i < waypoints.Count && checkedDistance < laneChangeTransitionDistance; i++)
            {
                Transform point = waypoints[i];
                if (point == null) continue;
                checkedDistance += previousPoint == null
                    ? Vector3.Distance(body.position, point.position)
                    : Vector3.Distance(previousPoint.position, point.position);
                RoadLaneWaypointData pointLane = point.GetComponent<RoadLaneWaypointData>();
                if (pointLane == null || !pointLane.IsValid || pointLane.IsIntersection ||
                    pointLane.LaneCount != referenceLaneCount ||
                    pointLane.OneWay != referenceOneWay ||
                    Mathf.Abs(pointLane.RoadWidth - referenceWidth) > 1.0f)
                    return false;
                previousPoint = point;
            }

            Vector3 forward = body.rotation * Vector3.forward;
            Vector3 right = body.rotation * Vector3.right;
            CivilianRoadTrafficAI lead = null;
            float nearestGap = float.PositiveInfinity;

            for (int i = 0; i < ActiveVehicles.Count; i++)
            {
                CivilianRoadTrafficAI other = ActiveVehicles[i];
                if (other == null || other == this || !other.isActiveAndEnabled ||
                    other.body == null) continue;
                Vector3 offset = other.body.position - body.position;
                float longitudinal = Vector3.Dot(offset, forward);
                if (longitudinal <= 0f || longitudinal >= nearestGap ||
                    Mathf.Abs(Vector3.Dot(offset, right)) > laneDetectionHalfWidth)
                    continue;
                if (Vector3.Dot(forward, other.body.rotation * Vector3.forward) < 0.65f)
                    continue;
                nearestGap = longitudinal;
                lead = other;
            }

            float desiredSpeed = cruiseSpeed * (refusedPoliceStop ? refusalSpeedMultiplier : 1f);
            if (lead == null || lead.currentSpeed >= desiredSpeed - 1f ||
                nearestGap > Mathf.Min(laneChangeTriggerGap,
                    minimumFollowingGap + currentSpeed * timeHeadway + 5f))
                return false;

            float lateralDelta = laneData.GetLaneOffset(adjacentLane) -
                laneData.GetLaneOffset(laneData.LaneIndex);
            if (Mathf.Abs(lateralDelta) < 0.25f) return false;

            // Check beside, ahead and farther ahead in the target lane so a
            // vehicle alongside cannot be clipped during the lateral transition.
            for (int sample = -1; sample < 4; sample++)
            {
                Vector3 clearanceCenter = body.position + Vector3.up * 0.8f +
                    forward * (laneChangeLookAhead * sample) + right * lateralDelta;
                int hitCount = Physics.OverlapBoxNonAlloc(clearanceCenter,
                    laneChangeClearanceHalfExtents, LaneChangeHits, body.rotation,
                    ~0, QueryTriggerInteraction.Ignore);
                if (hitCount >= LaneChangeHits.Length) return false;
                for (int i = 0; i < hitCount; i++)
                {
                    Collider hit = LaneChangeHits[i];
                    LaneChangeHits[i] = null;
                    if (hit == null || hit.transform == transform ||
                        hit.transform.IsChildOf(transform)) continue;
                    if (hit.bounds.max.y < body.position.y - 0.1f) continue;
                    return false;
                }
            }

            // Smoothly transition the route over distance instead of shifting
            // every future waypoint in one frame. Stop at the next junction.
            float travelled = 0f;
            Vector3 previousPosition = body.position;
            for (int i = waypointIndex; i < waypoints.Count; i++)
            {
                Transform point = waypoints[i];
                if (point == null) continue;
                travelled += Vector3.Distance(previousPosition, point.position);
                previousPosition = point.position;

                RoadLaneWaypointData pointLane = point.GetComponent<RoadLaneWaypointData>();
                if (pointLane == null || !pointLane.IsValid) continue;
                if (pointLane.IsIntersection) break;
                if (pointLane.LaneCount < 2) break;

                int targetLane = Mathf.Clamp(adjacentLane, 0, pointLane.LaneCount - 1);
                float pointDelta = pointLane.GetLaneOffset(targetLane) -
                    pointLane.GetLaneOffset(pointLane.LaneIndex);
                Vector3 tangent;
                if (i < waypoints.Count - 1 && waypoints[i + 1] != null)
                {
                    Vector3 previous = i > 0 && waypoints[i - 1] != null
                        ? waypoints[i - 1].position : body.position;
                    tangent = waypoints[i + 1].position - previous;
                }
                else if (i > 0 && waypoints[i - 1] != null)
                    tangent = point.position - waypoints[i - 1].position;
                else
                    tangent = forward;

                tangent.y = 0f;
                if (tangent.sqrMagnitude > 0.001f)
                {
                    float blend = Mathf.SmoothStep(0f, 1f,
                        Mathf.Clamp01(travelled / laneChangeTransitionDistance));
                    point.position += Vector3.Cross(Vector3.up, tangent.normalized) *
                        (pointDelta * blend);
                    pointLane.SetLaneIndex(targetLane);
                }
            }

            nextLaneChangeTime = Time.time + laneChangeCooldown;
            return true;
        }

        private bool IsBlockedByStaticObstacle()
        {
            Vector3 origin = body.position + Vector3.up * 0.65f;
            Vector3 forward = body.rotation * Vector3.forward;
            int hitCount = Physics.SphereCastNonAlloc(origin, obstacleCastRadius, forward,
                ObstacleHits, obstacleDetectionDistance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = ObstacleHits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform)) continue;
                if (hit.GetComponentInParent<CivilianRoadTrafficAI>() != null) continue;
                if (hit.GetComponentInParent<PoliceVehicleController>() != null) continue;
                if (hit.GetComponentInParent<RoadClosureBarrier>() != null) continue;
                if (hit.isTrigger) continue;
                return true;
            }
            return false;
        }

        private bool ShouldStopAtSignal()
        {
            float nearestDistance = float.PositiveInfinity;
            Vector3 origin = body.position + Vector3.up * 0.7f;
            bool shouldStop = false;

            if (cachedStopLines == null) RefreshStopLines();

            RoadTurnDirection approachTurn = RoadTurnDirection.Straight;
            for (int i = waypointIndex; waypoints != null && i < waypoints.Count; i++)
            {
                Transform routePoint = waypoints[i];
                if (routePoint == null) continue;
                RoadLaneWaypointData lane = routePoint.GetComponent<RoadLaneWaypointData>();
                if (lane != null && lane.IsIntersection)
                {
                    approachTurn = lane.TurnDirection;
                    break;
                }
            }

            foreach (TrafficStopLine line in cachedStopLines)
            {
                if (line == null || line.Signal == null ||
                    !line.MatchesTurn(approachTurn)) continue;
                if ((stopLineLayer.value & (1 << line.gameObject.layer)) == 0) continue;
                Vector3 offset = line.transform.position - origin;
                float distance = offset.magnitude;
                if (distance > Mathf.Min(signalLookAhead, line.DetectionRadius) ||
                    distance < 0.1f) continue;
                Vector3 vehicleForward = body.rotation * Vector3.forward;
                float forwardDot = Vector3.Dot(vehicleForward, offset / distance);
                if (forwardDot < 0.72f) continue;
                if (Vector3.Dot(vehicleForward, line.ApproachDirection) < 0.5f) continue;
                if (distance >= nearestDistance) continue;

                nearestDistance = distance;
                TrafficSignalPhase phase = line.Signal.Phase;
                bool protectedArrowBlocksMovement =
                    phase == TrafficSignalPhase.LeftArrowGreen &&
                    approachTurn != RoadTurnDirection.Left;
                bool uTurnBlocked = phase == TrafficSignalPhase.Green &&
                    approachTurn == RoadTurnDirection.UTurn;
                shouldStop = phase == TrafficSignalPhase.AllRed ||
                    protectedArrowBlocksMovement || uTurnBlocked ||
                    (phase == TrafficSignalPhase.Yellow && distance > yellowCautionDistance);
            }

            return shouldStop && nearestDistance <= stoppingDistance + currentSpeed * currentSpeed /
                (2f * Mathf.Max(0.5f, acceleration * 2.5f)) + 2f;
        }

        public void RefreshStopLines()
        {
            cachedStopLines = FindObjectsOfType<TrafficStopLine>();
        }

        private void SetBrakeLights(bool enabledNow)
        {
            if (brakeLights == null) return;
            foreach (Light lamp in brakeLights)
                if (lamp != null) lamp.enabled = enabledNow;
        }

        public void SetRoute(IList<Transform> route, bool loop = false)
        {
            waypoints.Clear();
            if (route != null)
                for (int i = 0; i < route.Count; i++)
                    if (route[i] != null) waypoints.Add(route[i]);
            waypointIndex = 0;
            routeFinished = false;
            loopRoute = loop;
        }

        private void OnDrawGizmosSelected()
        {
            if (waypoints == null || waypoints.Count < 2) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Count - 1; i++)
                if (waypoints[i] != null && waypoints[i + 1] != null)
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
        }
    }
}
