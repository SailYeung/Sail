using System;
using UnityEngine;
using UnityEngine.AI;

namespace MetroPolice.Support
{
    public enum BackupUnitState
    {
        Available,
        EnRoute,
        OnScene,
        FollowingPlayer,
        Returning
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public class BackupUnitAI : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField, Min(2f)] private float arrivalDistance = 5f;
        [SerializeField, Min(2f)] private float followDistance = 7f;
        [SerializeField, Min(0.1f)] private float followRefreshSeconds = 0.5f;

        private NavMeshAgent agent;
        private float nextRefresh;

        public BackupUnitState State { get; private set; } = BackupUnitState.Available;
        public event Action<BackupUnitAI, BackupUnitState> StateChanged;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        private void Update()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (State == BackupUnitState.EnRoute && !agent.pathPending &&
                agent.remainingDistance <= arrivalDistance)
            {
                agent.isStopped = true;
                SetState(BackupUnitState.OnScene);
            }
            else if (State == BackupUnitState.Returning && !agent.pathPending &&
                     agent.remainingDistance <= arrivalDistance)
            {
                agent.isStopped = true;
                SetState(BackupUnitState.Available);
            }
            else if (State == BackupUnitState.FollowingPlayer && playerTransform != null &&
                     Time.time >= nextRefresh)
            {
                nextRefresh = Time.time + followRefreshSeconds;
                if (Vector3.Distance(transform.position, playerTransform.position) > followDistance)
                {
                    agent.isStopped = false;
                    agent.SetDestination(playerTransform.position);
                }
                else
                {
                    agent.isStopped = true;
                }
            }
        }

        public bool RespondTo(Vector3 destination, Transform player)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return false;
            playerTransform = player;
            agent.isStopped = false;
            if (!agent.SetDestination(destination)) return false;
            SetState(BackupUnitState.EnRoute);
            return true;
        }

        public void FollowPlayer()
        {
            if (State != BackupUnitState.OnScene && State != BackupUnitState.EnRoute) return;
            if (playerTransform == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            agent.isStopped = false;
            agent.SetDestination(playerTransform.position);
            SetState(BackupUnitState.FollowingPlayer);
        }

        public void HoldPosition()
        {
            if (State != BackupUnitState.OnScene && State != BackupUnitState.FollowingPlayer) return;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            agent.isStopped = true;
            SetState(BackupUnitState.OnScene);
        }

        public void StandDown(Vector3 returnPoint)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            agent.isStopped = false;
            if (agent.SetDestination(returnPoint)) SetState(BackupUnitState.Returning);
        }

        private void SetState(BackupUnitState next)
        {
            State = next;
            StateChanged?.Invoke(this, next);
        }
    }
}