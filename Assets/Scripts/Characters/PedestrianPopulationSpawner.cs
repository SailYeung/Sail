using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MetroPolice.Characters
{
    /// <summary>
    /// Bounded, pooled pedestrian population around the player. Requires a baked
    /// NavMesh and a civilian humanoid prefab; it never creates unbounded NPCs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PedestrianPopulationSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private GameObject civilianPrefab;
        [SerializeField] private GameObject[] civilianVariants = new GameObject[0];

        [Header("Population budget")]
        [SerializeField, Min(0)] private int targetPopulation = 18;
        [SerializeField, Min(1)] private int hardPopulationLimit = 28;
        [SerializeField, Min(1f)] private float spawnRadius = 75f;
        [SerializeField, Min(1f)] private float despawnRadius = 105f;
        [SerializeField, Min(0f)] private float minimumPlayerDistance = 16f;
        [SerializeField, Min(0.1f)] private float spawnInterval = 0.8f;
        [SerializeField, Min(0.1f)] private float navMeshSampleRadius = 8f;

        private readonly List<GameObject> active = new List<GameObject>();
        private readonly Stack<GameObject> pool = new Stack<GameObject>();
        private float nextSpawnTime;

        private void Update()
        {
            if (player == null || civilianPrefab == null) return;
            RemoveDestroyed();
            DespawnDistant();
            int budget = Mathf.Clamp(targetPopulation, 0, hardPopulationLimit);
            if (active.Count >= budget || Time.time < nextSpawnTime) return;

            nextSpawnTime = Time.time + spawnInterval;
            if (TryFindSpawnPoint(out Vector3 position))
                Spawn(position);
        }

        private GameObject SelectCivilianPrefab()
        {
            if (civilianVariants != null && civilianVariants.Length > 0)
            {
                int start = Random.Range(0, civilianVariants.Length);
                for (int i = 0; i < civilianVariants.Length; i++)
                {
                    GameObject candidate = civilianVariants[(start + i) % civilianVariants.Length];
                    if (candidate != null) return candidate;
                }
            }
            return civilianPrefab;
        }

        private bool TryFindSpawnPoint(out Vector3 position)
        {
            position = Vector3.zero;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * spawnRadius;
                if (offset.magnitude < minimumPlayerDistance) continue;
                Vector3 candidate = player.position + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit,
                        navMeshSampleRadius, NavMesh.AllAreas))
                    continue;

                float distance = Vector3.Distance(hit.position, player.position);
                if (distance < minimumPlayerDistance || distance > spawnRadius + navMeshSampleRadius)
                    continue;

                position = hit.position;
                return true;
            }
            return false;
        }

        private void Spawn(Vector3 position)
        {
            GameObject pedestrian = pool.Count > 0 ? pool.Pop() : Instantiate(SelectCivilianPrefab());
            pedestrian.transform.SetPositionAndRotation(position,
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            pedestrian.SetActive(true);

            NavMeshAgent agent = pedestrian.GetComponent<NavMeshAgent>();
            if (agent == null) agent = pedestrian.AddComponent<NavMeshAgent>();
            agent.speed = 1.45f;
            agent.angularSpeed = 420f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.25f;
            agent.enabled = true;
            agent.Warp(position);

            var wander = pedestrian.GetComponent<PedestrianWanderAI>();
            if (wander == null) wander = pedestrian.AddComponent<PedestrianWanderAI>();
            wander.SetWanderCenter(pedestrian.transform);
            if (pedestrian.GetComponent<HumanoidAnimationDriver>() == null)
                pedestrian.AddComponent<HumanoidAnimationDriver>();
            active.Add(pedestrian);
        }

        private void DespawnDistant()
        {
            float radiusSquared = despawnRadius * despawnRadius;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                GameObject pedestrian = active[i];
                if (pedestrian == null)
                {
                    active.RemoveAt(i);
                    continue;
                }

                if ((pedestrian.transform.position - player.position).sqrMagnitude <= radiusSquared)
                    continue;

                NavMeshAgent agent = pedestrian.GetComponent<NavMeshAgent>();
                if (agent != null) agent.enabled = false;
                pedestrian.SetActive(false);
                pool.Push(pedestrian);
                active.RemoveAt(i);
            }
        }

        private void RemoveDestroyed()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i] == null) active.RemoveAt(i);
        }

        private void OnDisable()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                GameObject pedestrian = active[i];
                if (pedestrian == null) continue;
                NavMeshAgent agent = pedestrian.GetComponent<NavMeshAgent>();
                if (agent != null) agent.enabled = false;
                pedestrian.SetActive(false);
                pool.Push(pedestrian);
            }
            active.Clear();
        }
    }
}
