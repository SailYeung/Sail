using UnityEngine;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Coordinates two conflicting approaches so both axes are never green together.
    /// Assign signal heads on each approach to the corresponding group.
    /// </summary>
    public sealed class TrafficIntersectionController : MonoBehaviour
    {
        [SerializeField] private TrafficSignalController[] northSouthSignals;
        [SerializeField] private TrafficSignalController[] eastWestSignals;
        [SerializeField, Min(1f)] private float greenDuration = 18f;
        [SerializeField, Min(0.5f)] private float yellowDuration = 3f;
        [SerializeField, Min(0.5f)] private float allRedDuration = 1.5f;

        private enum Stage { NorthSouthGreen, NorthSouthYellow, AllRedToEastWest,
            EastWestGreen, EastWestYellow, AllRedToNorthSouth }

        private Stage stage;
        private float timer;

        private void Awake()
        {
            SetGroupExternalControl(northSouthSignals);
            SetGroupExternalControl(eastWestSignals);
        }

        private void OnEnable()
        {
            SetStage(Stage.NorthSouthGreen);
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

        private void SetStage(Stage next)
        {
            stage = next;
            timer = 0f;
            TrafficSignalPhase ns = next == Stage.NorthSouthGreen
                ? TrafficSignalPhase.Green
                : next == Stage.NorthSouthYellow ? TrafficSignalPhase.Yellow : TrafficSignalPhase.AllRed;
            TrafficSignalPhase ew = next == Stage.EastWestGreen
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
