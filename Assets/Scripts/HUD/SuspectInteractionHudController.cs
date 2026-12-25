using UnityEngine;
using UnityEngine.UI;
using MetroPolice.Police;
using MetroPolice.UI;

namespace MetroPolice.HUD
{
    /// <summary>Discovers the nearest suspect and exposes the existing command/detention workflow.</summary>
    [DisallowMultipleComponent]
    public sealed class SuspectInteractionHudController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private SuspectCommandController commands;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text heading;
        [SerializeField] private Text status;
        [SerializeField] private MobileActionButton showHandsButton;
        [SerializeField] private MobileActionButton turnAroundButton;
        [SerializeField] private MobileActionButton kneelButton;
        [SerializeField] private MobileActionButton detainButton;
        [SerializeField] private MobileActionButton followButton;
        [SerializeField] private MobileActionButton stayButton;
        [SerializeField] private MobileActionButton releaseButton;
        [SerializeField, Min(1f)] private float detectionRadius = 3.5f;

        private SuspectBehaviorAI activeSuspect;
        private float nextScan;
        private string feedback = "ISSUE VERBAL COMMANDS";

        private void OnEnable()
        {
            if (commands != null) commands.InteractionFeedback += SetFeedback;
        }

        private void OnDisable()
        {
            if (commands != null) commands.InteractionFeedback -= SetFeedback;
        }

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (player == null || commands == null) return;
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.2f;
                FindNearestSuspect();
            }

            if (activeSuspect == null) return;
            if (showHandsButton != null && showHandsButton.WasPressedThisFrame) commands.CommandShowHands();
            if (turnAroundButton != null && turnAroundButton.WasPressedThisFrame) commands.CommandTurnAround();
            if (kneelButton != null && kneelButton.WasPressedThisFrame) commands.CommandKneel();
            if (detainButton != null && detainButton.WasPressedThisFrame) commands.ApplyDetention();
            if (followButton != null && followButton.WasPressedThisFrame) commands.CommandFollow();
            if (stayButton != null && stayButton.WasPressedThisFrame) commands.CommandStay();
            if (releaseButton != null && releaseButton.WasPressedThisFrame) commands.ReleaseSubject();

            if (status != null) status.text = feedback + "  |  " + activeSuspect.State.ToString().ToUpperInvariant();
        }

        private void FindNearestSuspect()
        {
            SuspectBehaviorAI[] suspects = FindObjectsByType<SuspectBehaviorAI>(FindObjectsSortMode.None);
            SuspectBehaviorAI nearest = null;
            float best = detectionRadius * detectionRadius;
            for (int i = 0; i < suspects.Length; i++)
            {
                SuspectBehaviorAI candidate = suspects[i];
                if (candidate == null || !candidate.isActiveAndEnabled ||
                    candidate.State == SuspectState.Released ||
                    candidate.State == SuspectState.Transported ||
                    candidate.State == SuspectState.AtStation) continue;
                float distance = (candidate.transform.position - player.position).sqrMagnitude;
                if (distance < best) { best = distance; nearest = candidate; }
            }

            if (nearest == activeSuspect) return;
            activeSuspect = nearest;
            commands.SetActiveSuspect(activeSuspect);
            bool visible = activeSuspect != null;
            if (panel != null) panel.SetActive(visible);
            if (heading != null && visible) heading.text = "SUBJECT: " + activeSuspect.name.ToUpperInvariant();
            feedback = visible ? "SUBJECT IN CONTACT RANGE" : "NO SUBJECT";
        }

        public void SetFeedback(string message)
        {
            if (!string.IsNullOrWhiteSpace(message)) feedback = message;
        }
    }
}
