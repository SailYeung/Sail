using System;
using UnityEngine;
using UnityEngine.AI;

namespace MetroPolice.Police
{
    public enum SuspectDisposition { Cooperative, Nervous, Defiant }
    public enum SuspectState { Calm, HandsVisible, FacingAway, Kneeling, Refusing, Fleeing, Detained, Escorted, Released, Transported, AtStation, Booked }
    public enum SuspectCommand { Stop, ShowHands, TurnAround, Kneel, Stand, Stay, FollowOfficer }

    /// <summary>Lightweight, configurable civilian response state machine.</summary>
    public class SuspectBehaviorAI : MonoBehaviour
    {
        [SerializeField] private SuspectDisposition disposition = SuspectDisposition.Cooperative;
        [SerializeField] private SuspectState state = SuspectState.Calm;
        [SerializeField, Range(0f, 1f)] private float cooperativeResponse = 0.9f;
        [SerializeField, Range(0f, 1f)] private float fleeResponse = 0.05f;
        [SerializeField] private Transform officerTransform;
        [SerializeField, Min(5f)] private float fleeDistance = 24f;
        [SerializeField, Min(0.2f)] private float fleeRepathInterval = 1f;
        [SerializeField, Min(0.5f)] private float escortFollowDistance = 1.8f;
        [SerializeField, Min(0.1f)] private float escortRefreshInterval = 0.35f;

        private NavMeshAgent agent;
        private float nextFleeRepath;
        private float originalAgentSpeed;

        public SuspectState State => state;
        public SuspectDisposition Disposition => disposition;
        public event Action<SuspectState> StateChanged;
        public event Action<string> Response;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) originalAgentSpeed = agent.speed;
        }

        private void Update()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (state == SuspectState.Escorted)
            {
                if (officerTransform == null || Time.time < nextFleeRepath) return;
                nextFleeRepath = Time.time + escortRefreshInterval;
                agent.speed = originalAgentSpeed;
                if (Vector3.Distance(transform.position, officerTransform.position) > escortFollowDistance)
                {
                    agent.isStopped = false;
                    agent.SetDestination(officerTransform.position);
                }
                else
                {
                    agent.isStopped = true;
                }
                return;
            }
            if (state != SuspectState.Fleeing)
            {
                if (agent.speed != originalAgentSpeed) agent.speed = originalAgentSpeed;
                agent.isStopped = true;
                return;
            }
            if (officerTransform == null || Time.time < nextFleeRepath) return;
            nextFleeRepath = Time.time + fleeRepathInterval;
            agent.speed = Mathf.Max(originalAgentSpeed, 5.5f);
            Vector3 away = transform.position - officerTransform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            Vector3 candidate = transform.position + away.normalized * fleeDistance +
                Random.insideUnitSphere * 7f;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, fleeDistance, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
        }

        public void ConfigureDisposition(SuspectDisposition next, float responseChance, float fleeChance)
        {
            disposition = next;
            cooperativeResponse = Mathf.Clamp01(responseChance);
            fleeResponse = Mathf.Clamp01(fleeChance);
        }

        public void SetOfficerTransform(Transform officer)
        {
            officerTransform = officer;
            if (state == SuspectState.Fleeing) nextFleeRepath = 0f;
        }

        public void IssueCommand(SuspectCommand command)
        {
            if (state == SuspectState.Released)
            {
                Notify("The subject has been released and is no longer accepting commands.");
                return;
            }

            if (state == SuspectState.Detained)
            {
                if (command == SuspectCommand.FollowOfficer)
                {
                    SetState(SuspectState.Escorted);
                    Notify("The detained subject is following the officer.");
                }
                else if (command == SuspectCommand.Stay)
                {
                    Notify("The detained subject remains in place.");
                }
                else
                {
                    Notify("The detained subject cannot perform that command.");
                }
                return;
            }

            if (state == SuspectState.Escorted)
            {
                if (command == SuspectCommand.Stay)
                {
                    SetState(SuspectState.Detained);
                    Notify("The subject has stopped and remains detained.");
                }
                else
                {
                    Notify("The subject is currently being escorted.");
                }
                return;
            }

            if (state == SuspectState.Fleeing)
            {
                Notify("The subject is fleeing and cannot hear the command.");
                return;
            }

            if (UnityEngine.Random.value > cooperativeResponse)
            {
                if (UnityEngine.Random.value < fleeResponse)
                {
                    SetState(SuspectState.Fleeing);
                    Notify("The subject ignored the command and fled.");
                }
                else
                {
                    SetState(SuspectState.Refusing);
                    Notify("The subject is refusing to comply.");
                }
                return;
            }

            switch (command)
            {
                case SuspectCommand.Stop:
                case SuspectCommand.Stay:
                    SetState(SuspectState.Calm);
                    Notify("The subject stopped and is staying in place.");
                    break;
                case SuspectCommand.ShowHands:
                    SetState(SuspectState.HandsVisible);
                    Notify("The subject raised their hands.");
                    break;
                case SuspectCommand.TurnAround:
                    if (state != SuspectState.HandsVisible && state != SuspectState.Kneeling)
                    {
                        Notify("The subject needs to show their hands first.");
                        return;
                    }
                    SetState(SuspectState.FacingAway);
                    Notify("The subject turned around.");
                    break;
                case SuspectCommand.Kneel:
                    if (state != SuspectState.HandsVisible && state != SuspectState.FacingAway)
                    {
                        Notify("The subject needs to show their hands before kneeling.");
                        return;
                    }
                    SetState(SuspectState.Kneeling);
                    Notify("The subject knelt down.");
                    break;
                case SuspectCommand.Stand:
                    SetState(SuspectState.Calm);
                    Notify("The subject stood up.");
                    break;
                case SuspectCommand.FollowOfficer:
                    if (state != SuspectState.Detained)
                    {
                        Notify("The subject must be detained before escorting.");
                        return;
                    }
                    SetState(SuspectState.Escorted);
                    Notify("The subject is following the officer.");
                    break;
            }
        }

        public bool TryDetain()
        {
            if (state != SuspectState.Kneeling)
            {
                Notify("The subject must be kneeling before detention can be applied.");
                return false;
            }
            SetState(SuspectState.Detained);
            Notify("The subject is detained.");
            return true;
        }

        public void SetTransported()
        {
            if (state != SuspectState.Detained && state != SuspectState.Escorted && state != SuspectState.AtStation) return;
            SetState(SuspectState.Transported);
            Notify("The detained subject is secured in the transport vehicle.");
        }

        public void SetAtStation()
        {
            if (state != SuspectState.Transported) return;
            SetState(SuspectState.AtStation);
            Notify("The detained subject has arrived at the station.");
        }

        public void CompleteBooking()
        {
            if (state != SuspectState.AtStation)
            {
                Notify("The subject must arrive at the station before booking.");
                return;
            }
            SetState(SuspectState.Booked);
            Notify("Booking completed.");
        }

        public void ReleaseSubject()
        {
            if (state != SuspectState.Detained && state != SuspectState.Escorted)
            {
                Notify("The subject is not in custody.");
                return;
            }
            SetState(SuspectState.Released);
            Notify("The subject has been released.");
        }

        private void SetState(SuspectState next)
        {
            state = next;
            StateChanged?.Invoke(state);
        }

        private void Notify(string message)
        {
            Response?.Invoke(message);
            Debug.Log("[METRO POLICE SUSPECT] " + message, this);
        }
    }
}