using UnityEngine;
using MetroPolice.Vehicles;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Two-phase signal controller with safe all-red clearance and emergency-vehicle pre-emption.
    /// </summary>
    public sealed class TrafficIntersectionController : MonoBehaviour
    {
        [SerializeField] private TrafficSignalController[] northSouthSignals;
        [SerializeField] private TrafficSignalController[] eastWestSignals;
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
            NorthSouthGreen, NorthSouthYellow, AllRedToEastWest,
            EastWestGreen, EastWestYellow, AllRedToNorthSouth,
            EmergencyAllRed, EmergencyNorthSouthGreen, EmergencyEastWestGreen,
            EmergencyReleaseAllRed
        }

        private Stage stage;
        private float timer;
        private bool emergencyNorthSouth;

        private void Awake()
        {
            SetGroupExternalControl(northSouthSignals);
            SetGroupExternalControl(eastWestSignals);
        }

        private void OnEnable() { SetStage(Stage.NorthSouthGreen); }

        private static void SetGroupExternalControl(TrafficSignalController[] group)
        {
            if (group == null) return;
            foreach (TrafficSignalController signal in group)
                if (signal != null) signal.SetExternallyControlled(true);
        }

        private void Update()
        {
            timer += Time.deltaTime;

            if (stage != Stage.EmergencyAllRed &&
                stage != Stage.EmergencyNorthSouthGreen &&
                stage != Stage.EmergencyEastWestGreen &&
                stage != Stage.EmergencyReleaseAllRed &&
                emergencyPreemptionEnabled &&
                TryGetEmergencyApproach(out bool requestedNorthSouth))
            {
                emergencyNorthSouth = requestedNorthSouth;
                SetStage(Stage.EmergencyAllRed);
                return;
            }

            if (stage == Stage.EmergencyAllRed)
            {
                if (timer >= allRedDuration)
                    SetStage(emergencyNorthSouth
                        ? Stage.EmergencyNorthSouthGreen : Stage.EmergencyEastWestGreen);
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
                    emergencyNorthSouth = requestedAxis;
                    SetStage(Stage.EmergencyAllRed);
                    return;
                }

                if ((!stillRequested && timer >= minimumEmergencyGreen) ||
                    timer >= maximumEmergencyHold)
                    SetStage(Stage.EmergencyReleaseAllRed);
                return;
            }

            if (stage == Stage.EmergencyReleaseAllRed)
            {
                if (timer >= allRedDuration) SetStage(Stage.NorthSouthGreen);
                return;
            }

            float duration = stage == Stage.NorthSouthGreen || stage == Stage.EastWestGreen
                ? greenDuration
                : stage == Stage.NorthSouthYellow || stage == Stage.EastWestYellow
                    ? yellowDuration : allRedDuration;
            if (timer < duration) return;

            switch (stage)
            {
                case Stage.NorthSouthGreen: SetStage(Stage.NorthSouthYellow); break;
                case Stage.NorthSouthYellow: SetStage(Stage.AllRedToEastWest); break;
                case Stage.AllRedToEastWest: SetStage(Stage.EastWestGreen); break;
                case Stage.EastWestGreen: SetStage(Stage.EastWestYellow); break;
                case Stage.EastWestYellow: SetStage(Stage.AllRedToNorthSouth); break;
                default: SetStage(Stage.NorthSouthGreen); break;
            }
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
                Vector3 heading = patrol.transform.forward;
                if (Vector3.Dot(heading, towardIntersection) < 0.2f) continue;

                nearest = distance;
                northSouth = Mathf.Abs(offset.z) >= Mathf.Abs(offset.x);
                found = true;
            }
            return found;
        }

        private void SetStage(Stage next)
        {
            stage = next;
            timer = 0f;
            TrafficSignalPhase ns = next == Stage.NorthSouthGreen ||
                next == Stage.EmergencyNorthSouthGreen
                ? TrafficSignalPhase.Green
                : next == Stage.NorthSouthYellow ? TrafficSignalPhase.Yellow : TrafficSignalPhase.AllRed;
            TrafficSignalPhase ew = next == Stage.EastWestGreen ||
                next == Stage.EmergencyEastWestGreen
                ? TrafficSignalPhase.Green
                : next == Stage.EastWestYellow ? TrafficSignalPhase.Yellow : TrafficSignalPhase.AllRed;
            Apply(northSouthSignals, ns);
            Apply(eastWestSignals, ew);
        }

        private static void Apply(TrafficSignalController[] group, TrafficSignalPhase phase)
        {
            if (group == null) return;
            foreach (TrafficSignalController signal in group)
                if (signal != null) signal.ForcePhase(phase);
        }
    }
}
