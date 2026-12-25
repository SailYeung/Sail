using UnityEngine;
using MetroPolice.Vehicles;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Protected left-turn phases, two-axis through phases, all-red clearance,
    /// and emergency-vehicle pre-emption.
    /// </summary>
    public sealed class TrafficIntersectionController : MonoBehaviour
    {
        [SerializeField] private TrafficSignalController[] northSouthSignals;
        [SerializeField] private TrafficSignalController[] eastWestSignals;
        [Header("Protected left-turn arrows")]
        [SerializeField] private TrafficSignalController[] northSouthLeftSignals;
        [SerializeField] private TrafficSignalController[] eastWestLeftSignals;
        [SerializeField] private Vector3 northSouthAxis = Vector3.forward;
        [SerializeField] private Vector3 eastWestAxis = Vector3.right;
        [SerializeField, Min(1f)] private float leftArrowDuration = 5f;
        [SerializeField, Min(1f)] private float greenDuration = 18f;
        [SerializeField, Min(0.5f)] private float yellowDuration = 3f;
        [SerializeField, Min(0.5f)] private float allRedDuration = 1.5f;

        [Header("Emergency pre-emption")]
        [SerializeField] private bool emergencyPreemptionEnabled = true;
        [SerializeField, Min(10f)] private float emergencyDetectionRadius = 100f;
        [SerializeField, Min(1f)] private float minimumEmergencyGreen = 8f;
        [SerializeField, Min(5f)] private float maximumEmergencyHold = 35f;

        private enum Stage
        {
            NorthSouthLeftArrow, NorthSouthLeftArrowYellow,
            AllRedBeforeNorthSouthThrough, NorthSouthGreen, NorthSouthYellow,
            AllRedToEastWest,
            EastWestLeftArrow, EastWestLeftArrowYellow,
            AllRedBeforeEastWestThrough, EastWestGreen, EastWestYellow,
            AllRedToNorthSouth,
            EmergencyClearNorthSouth, EmergencyClearEastWest, EmergencyAllRed,
            EmergencyNorthSouthGreen, EmergencyEastWestGreen, EmergencyReleaseAllRed
        }

        private Stage stage;
        private float timer;
        private bool emergencyNorthSouth;
        private bool releaseAfterEmergencyClear;
        private bool emergencyClearingLeftArrow;

        public int ConfiguredSignalCount =>
            Count(northSouthSignals) + Count(eastWestSignals) +
            Count(northSouthLeftSignals) + Count(eastWestLeftSignals);

        public bool HasValidSignalGroups =>
            northSouthSignals != null && northSouthSignals.Length > 0 &&
            eastWestSignals != null && eastWestSignals.Length > 0 &&
            northSouthLeftSignals != null && northSouthLeftSignals.Length > 0 &&
            eastWestLeftSignals != null && eastWestLeftSignals.Length > 0;

        public bool HasConflictingGreenMovements
        {
            get
            {
                int activeGroups = (HasGreen(northSouthSignals) ? 1 : 0) +
                    (HasGreen(eastWestSignals) ? 1 : 0) +
                    (HasGreen(northSouthLeftSignals) ? 1 : 0) +
                    (HasGreen(eastWestLeftSignals) ? 1 : 0);
                return activeGroups > 1;
            }
        }

        private static int Count(TrafficSignalController[] group)
        {
            return group == null ? 0 : group.Length;
        }

        private static bool HasGreen(TrafficSignalController[] group)
        {
            if (group == null) return false;
            for (int i = 0; i < group.Length; i++)
                if (group[i] != null && group[i].IsGreenMovement) return true;
            return false;
        }

        private void Awake()
        {
            SetGroupExternalControl(northSouthSignals);
            SetGroupExternalControl(eastWestSignals);
            SetGroupExternalControl(northSouthLeftSignals);
            SetGroupExternalControl(eastWestLeftSignals);
        }

        private void OnEnable() { SetStage(Stage.NorthSouthLeftArrow); }

        public void SetRoadAxes(Vector3 firstAxis, Vector3 secondAxis)
        {
            firstAxis.y = 0f;
            secondAxis.y = 0f;
            if (firstAxis.sqrMagnitude > 0.001f) northSouthAxis = firstAxis.normalized;
            if (secondAxis.sqrMagnitude > 0.001f) eastWestAxis = secondAxis.normalized;
        }

        public void ConfigureSignalGroups(TrafficSignalController[] firstThrough,
            TrafficSignalController[] secondThrough, TrafficSignalController[] firstLeft,
            TrafficSignalController[] secondLeft, Vector3 firstAxis, Vector3 secondAxis,
            float arrowSeconds, float greenSeconds)
        {
            northSouthSignals = firstThrough ?? new TrafficSignalController[0];
            eastWestSignals = secondThrough ?? new TrafficSignalController[0];
            northSouthLeftSignals = firstLeft ?? new TrafficSignalController[0];
            eastWestLeftSignals = secondLeft ?? new TrafficSignalController[0];
            leftArrowDuration = Mathf.Max(1f, arrowSeconds);
            greenDuration = Mathf.Max(1f, greenSeconds);
            SetRoadAxes(firstAxis, secondAxis);
            SetGroupExternalControl(northSouthSignals);
            SetGroupExternalControl(eastWestSignals);
            SetGroupExternalControl(northSouthLeftSignals);
            SetGroupExternalControl(eastWestLeftSignals);
            SetStage(Stage.NorthSouthLeftArrow);
        }

        private static void SetGroupExternalControl(TrafficSignalController[] group)
        {
            if (group == null) return;
            foreach (TrafficSignalController signal in group)
                if (signal != null) signal.SetExternallyControlled(true);
        }

        private void Update()
        {
            timer += Time.deltaTime;

            if (!IsEmergencyStage(stage) && emergencyPreemptionEnabled &&
                TryGetEmergencyApproach(out bool requestedNorthSouth))
            {
                emergencyNorthSouth = requestedNorthSouth;
                releaseAfterEmergencyClear = false;
                emergencyClearingLeftArrow = IsLeftArrowStage(stage);
                if (IsNorthSouthStage(stage))
                    SetStage(Stage.EmergencyClearNorthSouth);
                else if (IsEastWestStage(stage))
                    SetStage(Stage.EmergencyClearEastWest);
                else
                    SetStage(Stage.EmergencyAllRed);
                return;
            }

            if (stage == Stage.EmergencyClearNorthSouth ||
                stage == Stage.EmergencyClearEastWest)
            {
                if (timer >= yellowDuration) SetStage(Stage.EmergencyAllRed);
                return;
            }

            if (stage == Stage.EmergencyAllRed)
            {
                if (timer >= allRedDuration)
                {
                    if (releaseAfterEmergencyClear ||
                        !TryGetEmergencyApproach(out emergencyNorthSouth))
                        SetStage(Stage.EmergencyReleaseAllRed);
                    else
                        SetStage(emergencyNorthSouth
                            ? Stage.EmergencyNorthSouthGreen : Stage.EmergencyEastWestGreen);
                }
                return;
            }

            if (stage == Stage.EmergencyNorthSouthGreen ||
                stage == Stage.EmergencyEastWestGreen)
            {
                bool stillRequested = emergencyPreemptionEnabled &&
                    TryGetEmergencyApproach(out bool requestedAxis);
                if (stillRequested && requestedAxis != emergencyNorthSouth &&
                    timer >= minimumEmergencyGreen)
                {
                    bool currentNorthSouth = stage == Stage.EmergencyNorthSouthGreen;
                    emergencyNorthSouth = requestedAxis;
                    releaseAfterEmergencyClear = false;
                    emergencyClearingLeftArrow = false;
                    SetStage(currentNorthSouth
                        ? Stage.EmergencyClearNorthSouth : Stage.EmergencyClearEastWest);
                    return;
                }

                if ((!stillRequested && timer >= minimumEmergencyGreen) ||
                    timer >= maximumEmergencyHold)
                {
                    releaseAfterEmergencyClear = true;
                    emergencyClearingLeftArrow = false;
                    SetStage(stage == Stage.EmergencyNorthSouthGreen
                        ? Stage.EmergencyClearNorthSouth : Stage.EmergencyClearEastWest);
                }
                return;
            }

            if (stage == Stage.EmergencyReleaseAllRed)
            {
                if (timer >= allRedDuration) SetStage(Stage.NorthSouthLeftArrow);
                return;
            }

            float duration = IsLeftArrowStage(stage) ? leftArrowDuration :
                stage == Stage.NorthSouthGreen || stage == Stage.EastWestGreen
                    ? greenDuration :
                stage == Stage.NorthSouthLeftArrowYellow ||
                stage == Stage.EastWestLeftArrowYellow ||
                stage == Stage.NorthSouthYellow || stage == Stage.EastWestYellow
                    ? yellowDuration : allRedDuration;
            if (timer < duration) return;

            switch (stage)
            {
                case Stage.NorthSouthLeftArrow:
                    SetStage(Stage.NorthSouthLeftArrowYellow); break;
                case Stage.NorthSouthLeftArrowYellow:
                    SetStage(Stage.AllRedBeforeNorthSouthThrough); break;
                case Stage.AllRedBeforeNorthSouthThrough:
                    SetStage(Stage.NorthSouthGreen); break;
                case Stage.NorthSouthGreen:
                    SetStage(Stage.NorthSouthYellow); break;
                case Stage.NorthSouthYellow:
                    SetStage(Stage.AllRedToEastWest); break;
                case Stage.AllRedToEastWest:
                    SetStage(Stage.EastWestLeftArrow); break;
                case Stage.EastWestLeftArrow:
                    SetStage(Stage.EastWestLeftArrowYellow); break;
                case Stage.EastWestLeftArrowYellow:
                    SetStage(Stage.AllRedBeforeEastWestThrough); break;
                case Stage.AllRedBeforeEastWestThrough:
                    SetStage(Stage.EastWestGreen); break;
                case Stage.EastWestGreen:
                    SetStage(Stage.EastWestYellow); break;
                case Stage.EastWestYellow:
                    SetStage(Stage.AllRedToNorthSouth); break;
                default:
                    SetStage(Stage.NorthSouthLeftArrow); break;
            }
        }

        private static bool IsEmergencyStage(Stage value)
        {
            return value == Stage.EmergencyClearNorthSouth ||
                value == Stage.EmergencyClearEastWest ||
                value == Stage.EmergencyAllRed ||
                value == Stage.EmergencyNorthSouthGreen ||
                value == Stage.EmergencyEastWestGreen ||
                value == Stage.EmergencyReleaseAllRed;
        }

        private static bool IsLeftArrowStage(Stage value)
        {
            return value == Stage.NorthSouthLeftArrow ||
                value == Stage.NorthSouthLeftArrowYellow ||
                value == Stage.EastWestLeftArrow ||
                value == Stage.EastWestLeftArrowYellow;
        }

        private static bool IsNorthSouthStage(Stage value)
        {
            return value == Stage.NorthSouthLeftArrow ||
                value == Stage.NorthSouthLeftArrowYellow ||
                value == Stage.NorthSouthGreen || value == Stage.NorthSouthYellow;
        }

        private static bool IsEastWestStage(Stage value)
        {
            return value == Stage.EastWestLeftArrow ||
                value == Stage.EastWestLeftArrowYellow ||
                value == Stage.EastWestGreen || value == Stage.EastWestYellow;
        }

        private bool TryGetEmergencyApproach(out bool northSouth)
        {
            northSouth = false;
            var patrols = PoliceVehicleController.ActivePatrolVehicles;
            float nearest = float.PositiveInfinity;
            bool found = false;

            for (int i = 0; i < patrols.Count; i++)
            {
                PoliceVehicleController patrol = patrols[i];
                if (patrol == null || !patrol.isActiveAndEnabled ||
                    (!patrol.IsSirenOn && !patrol.AreEmergencyLightsOn)) continue;

                Vector3 offset = transform.position - patrol.transform.position;
                float distance = offset.magnitude;
                if (distance < 2f || distance > emergencyDetectionRadius || distance >= nearest) continue;
                Vector3 towardIntersection = offset / distance;
                if (Vector3.Dot(patrol.transform.forward, towardIntersection) < 0.2f) continue;
                nearest = distance;
                northSouth = Mathf.Abs(Vector3.Dot(offset, northSouthAxis)) >=
                    Mathf.Abs(Vector3.Dot(offset, eastWestAxis));
                found = true;
            }
            return found;
        }

        private void SetStage(Stage next)
        {
            stage = next;
            timer = 0f;

            TrafficSignalPhase ns = TrafficSignalPhase.AllRed;
            TrafficSignalPhase ew = TrafficSignalPhase.AllRed;
            TrafficSignalPhase nsLeft = TrafficSignalPhase.AllRed;
            TrafficSignalPhase ewLeft = TrafficSignalPhase.AllRed;

            switch (next)
            {
                case Stage.NorthSouthLeftArrow:
                    nsLeft = TrafficSignalPhase.LeftArrowGreen; break;
                case Stage.NorthSouthLeftArrowYellow:
                    nsLeft = TrafficSignalPhase.Yellow; break;
                case Stage.NorthSouthGreen:
                    ns = TrafficSignalPhase.Green; break;
                case Stage.NorthSouthYellow:
                    ns = TrafficSignalPhase.Yellow; break;
                case Stage.EastWestLeftArrow:
                    ewLeft = TrafficSignalPhase.LeftArrowGreen; break;
                case Stage.EastWestLeftArrowYellow:
                    ewLeft = TrafficSignalPhase.Yellow; break;
                case Stage.EastWestGreen:
                    ew = TrafficSignalPhase.Green; break;
                case Stage.EastWestYellow:
                    ew = TrafficSignalPhase.Yellow; break;
                case Stage.EmergencyClearNorthSouth:
                    if (emergencyClearingLeftArrow) nsLeft = TrafficSignalPhase.Yellow;
                    else ns = TrafficSignalPhase.Yellow;
                    break;
                case Stage.EmergencyClearEastWest:
                    if (emergencyClearingLeftArrow) ewLeft = TrafficSignalPhase.Yellow;
                    else ew = TrafficSignalPhase.Yellow;
                    break;
                case Stage.EmergencyNorthSouthGreen:
                    ns = TrafficSignalPhase.Green; break;
                case Stage.EmergencyEastWestGreen:
                    ew = TrafficSignalPhase.Green; break;
            }

            Apply(northSouthSignals, ns);
            Apply(eastWestSignals, ew);
            Apply(northSouthLeftSignals, nsLeft);
            Apply(eastWestLeftSignals, ewLeft);

            if (HasConflictingGreenMovements)
                Debug.LogError("[METRO POLICE] Conflicting green movements detected at " +
                    name + " during phase " + stage + ".", this);
        }

        private static void Apply(TrafficSignalController[] group, TrafficSignalPhase phase)
        {
            if (group == null) return;
            foreach (TrafficSignalController signal in group)
                if (signal != null) signal.ForcePhase(phase);
        }
    }
}
