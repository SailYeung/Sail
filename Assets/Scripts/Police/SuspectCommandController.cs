using System;
using UnityEngine;

namespace MetroPolice.Police
{
    /// <summary>Range-checked bridge for mobile suspect-interaction buttons.</summary>
    public class SuspectCommandController : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField] private SuspectBehaviorAI activeSuspect;
        [SerializeField, Min(1f)] private float interactionDistance = 3f;

        public event Action<string> InteractionFeedback;

        public void SetActiveSuspect(SuspectBehaviorAI suspect)
        {
            activeSuspect = suspect;
            if (activeSuspect != null) activeSuspect.SetOfficerTransform(playerTransform);
            Notify(suspect == null ? "No suspect selected." :
                "Interaction target: " + suspect.name);
        }

        public void CommandStop() => Issue(SuspectCommand.Stop);
        public void CommandShowHands() => Issue(SuspectCommand.ShowHands);
        public void CommandTurnAround() => Issue(SuspectCommand.TurnAround);
        public void CommandKneel() => Issue(SuspectCommand.Kneel);
        public void CommandStand() => Issue(SuspectCommand.Stand);
        public void CommandStay() => Issue(SuspectCommand.Stay);
        public void CommandFollow() => Issue(SuspectCommand.FollowOfficer);

        public void ApplyDetention()
        {
            if (!CanInteract()) return;
            activeSuspect.TryDetain();
        }

        public void ReleaseSubject()
        {
            if (!CanInteract()) return;
            activeSuspect.ReleaseSubject();
        }

        private void Issue(SuspectCommand command)
        {
            if (!CanInteract()) return;
            activeSuspect.IssueCommand(command);
        }

        private bool CanInteract()
        {
            if (playerTransform == null || activeSuspect == null)
            {
                Notify("Assign the player and active suspect references.");
                return false;
            }
            if (Vector3.Distance(playerTransform.position, activeSuspect.transform.position)
                > interactionDistance)
            {
                Notify("Move closer to interact with the subject.");
                return false;
            }
            return true;
        }

        private void Notify(string message)
        {
            InteractionFeedback?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }
    }
}