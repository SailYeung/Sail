using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Traffic
{
    /// <summary>Maintains a bounded pool of civilian vehicles with graph-generated routes.</summary>
    public sealed class RoadTrafficSpawner : MonoBehaviour
    {
        [SerializeField] private RoadTrafficRouteBuilder routeBuilder;
        [SerializeField] private CivilianRoadTrafficAI vehiclePrefab;
        [SerializeField] private MetroPolice.Navigation.RoadNavigationGraph roadGraph;
        [SerializeField, Min(0)] private int initialVehicleCount = 8;
        [SerializeField, Min(1)] private int maximumActiveVehicles = 20;
        [SerializeField, Min(0.5f)] private float spawnInterval = 4f;
        [SerializeField, Min(1f)] private float minimumSpawnSeparation = 24f;
        [SerializeField, Min(2f)] private float minimumCruiseSpeed = 8.5f;
        [SerializeField, Min(2f)] private float maximumCruiseSpeed = 13f;
        [SerializeField] private bool spawnContinuously = true;

        private sealed class SpawnedVehicle
        {
            public CivilianRoadTrafficAI vehicle;
            public Transform routeRoot;
        }

        private readonly List<SpawnedVehicle> active = new List<SpawnedVehicle>();
        private readonly List<Transform> routePoints = new List<Transform>();
        private float spawnTimer;

        private void Start()
        {
            for (int i = 0; i < initialVehicleCount && active.Count < maximumActiveVehicles; i++)
                SpawnVehicle();
        }

        private void Update()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].vehicle != null && !active[i].vehicle.IsRouteFinished) continue;
                if (active[i].vehicle != null) Destroy(active[i].vehicle.gameObject);
                if (active[i].routeRoot != null) Destroy(active[i].routeRoot.gameObject);
                active.RemoveAt(i);
            }

            if (!spawnContinuously || active.Count >= maximumActiveVehicles) return;
            spawnTimer += Time.deltaTime;
            if (spawnTimer < spawnInterval) return;
            spawnTimer = 0f;
            SpawnVehicle();
        }

        public bool SpawnVehicle()
        {
            if (routeBuilder == null || vehiclePrefab == null ||
                active.Count >= maximumActiveVehicles) return false;

            GameObject routeObject = new GameObject("Generated Traffic Route");
            routeObject.transform.SetParent(transform, false);
            if (!routeBuilder.TryBuildRandomRoute(routeObject.transform, routePoints))
            {
                Destroy(routeObject);
                return false;
            }

            Vector3 start = routePoints[0].position;
            float minimumSeparationSqr = minimumSpawnSeparation * minimumSpawnSeparation;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].vehicle == null) continue;
                if ((active[i].vehicle.transform.position - start).sqrMagnitude < minimumSeparationSqr)
                {
                    Destroy(routeObject);
                    return false;
                }
            }
            Vector3 direction = routePoints[1].position - start;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                Destroy(routeObject);
                return false;
            }

            Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            CivilianRoadTrafficAI vehicle = Instantiate(vehiclePrefab, start, rotation);
            CivilianDriverProfile profile = vehicle.GetComponent<CivilianDriverProfile>();
            if (profile != null) profile.GenerateRandomRecord();
            vehicle.SetRoadGraph(roadGraph);
            vehicle.SetCruiseSpeed(Random.Range(Mathf.Min(minimumCruiseSpeed, maximumCruiseSpeed),
                Mathf.Max(minimumCruiseSpeed, maximumCruiseSpeed)));
            vehicle.SetRoute(routePoints, false);
            active.Add(new SpawnedVehicle { vehicle = vehicle, routeRoot = routeObject.transform });
            return true;
        }

        public void ClearTraffic()
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].vehicle != null) Destroy(active[i].vehicle.gameObject);
                if (active[i].routeRoot != null) Destroy(active[i].routeRoot.gameObject);
            }
            active.Clear();
        }
    }
}
