using System;
using UnityEngine;

namespace MetroPolice.Traffic
{
    public enum TrafficSignalPhase
    {
        Green,
        LeftArrowGreen,
        Yellow,
        AllRed
    }

    /// <summary>
    /// Lightweight intersection signal cycle. Configure separate controllers
    /// for conflicting traffic directions; do not use one controller for all approaches.
    /// </summary>
    public sealed class TrafficSignalController : MonoBehaviour
    {
        [SerializeField] private Renderer redLamp;
        [SerializeField] private Renderer yellowLamp;
        [SerializeField] private Renderer greenLamp;
        [SerializeField] private Renderer leftArrowLamp;
        [SerializeField] private Renderer leftArrowYellowLamp;
        [SerializeField, Min(1f)] private float greenDuration = 18f;
        [SerializeField, Min(0.5f)] private float yellowDuration = 3f;
        [SerializeField, Min(0.5f)] private float allRedDuration = 1.5f;
        [SerializeField] private bool startGreen = true;
        [SerializeField] private bool externallyControlled = false;

        public TrafficSignalPhase Phase { get; private set; }
        public bool HasValidLampConfiguration =>
            (redLamp != null && yellowLamp != null && greenLamp != null) ||
            (leftArrowLamp != null && leftArrowYellowLamp != null);
        public bool IsGreenMovement =>
            Phase == TrafficSignalPhase.Green ||
            Phase == TrafficSignalPhase.LeftArrowGreen;
        public bool MayProceed => Phase == TrafficSignalPhase.Green ||
            Phase == TrafficSignalPhase.LeftArrowGreen;
        public bool MayProceedForTurn(RoadTurnDirection turn)
        {
            if (Phase == TrafficSignalPhase.AllRed || Phase == TrafficSignalPhase.Yellow)
                return false;
            if (Phase == TrafficSignalPhase.LeftArrowGreen)
                return turn == RoadTurnDirection.Left;
            return turn != RoadTurnDirection.UTurn;
        }
        public event Action<TrafficSignalPhase> PhaseChanged;

        private float phaseTimer;

        private void OnEnable()
        {
            SetPhase(startGreen ? TrafficSignalPhase.Green : TrafficSignalPhase.AllRed);
        }

        private void Update()
        {
            if (externallyControlled) return;
            phaseTimer += Time.deltaTime;
            float duration = Phase == TrafficSignalPhase.Green ||
                Phase == TrafficSignalPhase.LeftArrowGreen ? greenDuration :
                Phase == TrafficSignalPhase.Yellow ? yellowDuration : allRedDuration;
            if (phaseTimer < duration) return;

            switch (Phase)
            {
                case TrafficSignalPhase.Green: SetPhase(TrafficSignalPhase.Yellow); break;
                case TrafficSignalPhase.Yellow: SetPhase(TrafficSignalPhase.AllRed); break;
                default: SetPhase(TrafficSignalPhase.Green); break;
            }
        }

        public void ConfigureLamps(Renderer red, Renderer yellow, Renderer green,
            Renderer leftArrow, Renderer leftArrowYellow,
            bool isExternallyControlled = true)
        {
            redLamp = red;
            yellowLamp = yellow;
            greenLamp = green;
            leftArrowLamp = leftArrow;
            leftArrowYellowLamp = leftArrowYellow;
            startGreen = false;
            externallyControlled = isExternallyControlled;
            SetPhase(TrafficSignalPhase.AllRed);
        }

        public void SetExternallyControlled(bool controlled)
        {
            externallyControlled = controlled;
        }

        public void ForcePhase(TrafficSignalPhase phase)
        {
            SetPhase(phase);
        }

        private void SetPhase(TrafficSignalPhase phase)
        {
            Phase = phase;
            phaseTimer = 0f;
            SetLamp(redLamp, phase == TrafficSignalPhase.AllRed);
            SetLamp(yellowLamp, phase == TrafficSignalPhase.Yellow);
            SetLamp(greenLamp, phase == TrafficSignalPhase.Green);
            SetLamp(leftArrowLamp, phase == TrafficSignalPhase.LeftArrowGreen);
            SetLamp(leftArrowYellowLamp, phase == TrafficSignalPhase.Yellow &&
                leftArrowYellowLamp != null);
            PhaseChanged?.Invoke(phase);
        }

        private static void SetLamp(Renderer lamp, bool enabled)
        {
            if (lamp == null) return;
            lamp.enabled = enabled;
        }
    }
}
