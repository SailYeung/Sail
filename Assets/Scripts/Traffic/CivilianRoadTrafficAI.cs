using System.Collections.Generic;
using UnityEngine;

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
        private TrafficStopLine[] cachedStopLines;

        public float CurrentSpeed => currentSpeed;
        public bool IsStoppedForSignal => stoppedForSignal;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            RefreshStopLines();
        }

        private void FixedUpdate()
        {
            if (routeFinished || waypoints == null || waypoints.Count == 0) return;
            AdvanceWaypointIfReached();
            if (routeFinished) return;

            bool mustStop = ShouldStopAtSignal();
            float targetSpeed = mustStop ? 0f : cruiseSpeed;
            float rate = targetSpeed < currentSpeed ? acceleration * 2.5f : acceleration;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);
            stoppedForSignal = mustStop && currentSpeed <= 0.15f;
            SetBrakeLights(mustStop);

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
            if (target == null || Vector3.Distance(body.position, target.position) > waypointReachDistance)
                return;

            int next = waypointIndex + 1;
            if (next >= waypoints.Count)
            {
                if (!loopRoute) { currentSpeed = 0f; routeFinished = true; return; }
                next = 0;
            }
            waypointIndex = next;
        }

        private bool ShouldStopAtSignal()
        {
            float nearestDistance = float.PositiveInfinity;
            Vector3 origin = body.position + Vector3.up * 0.7f;
            bool shouldStop = false;

            if (cachedStopLines == null) RefreshStopLines();
            foreach (TrafficStopLine line in cachedStopLines)
            {
                if (line == null || line.Signal == null) continue;
                if ((stopLineLayer.value & (1 << line.gameObject.layer)) == 0) continue;
                Vector3 offset = line.transform.position - origin;
                float distance = offset.magnitude;
                if (distance > Mathf.Min(signalLookAhead, line.DetectionRadius) ||
                    distance < 0.1f) continue;
                float forwardDot = Vector3.Dot(body.rotation * Vector3.forward, offset / distance);
                if (forwardDot < 0.72f) continue;
                if (distance >= nearestDistance) continue;

                nearestDistance = distance;
                TrafficSignalPhase phase = line.Signal.Phase;
                shouldStop = phase == TrafficSignalPhase.AllRed ||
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
