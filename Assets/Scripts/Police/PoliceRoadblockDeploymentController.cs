using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Traffic;
using MetroPolice.Vehicles;

namespace MetroPolice.Police
{
    /// <summary>
    /// Builds a two-cone roadblock. Two placed cones define the road width;
    /// the generated solid closure volume is used by civilian traffic and routing.
    /// </summary>
    public sealed class PoliceRoadblockDeploymentController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PoliceVehicleTrunkController trunk;
        [SerializeField] private Transform officer;
        [SerializeField] private Transform placementOrigin;
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private Material tapeMaterial;

        [Header("Roadblock")]
        [SerializeField, Min(1f)] private float placementDistance = 2f;
        [SerializeField, Min(1f)] private float minimumWidth = 2f;
        [SerializeField, Min(2f)] private float maximumWidth = 18f;
        [SerializeField, Min(0.3f)] private float barrierDepth = 0.8f;
        [SerializeField, Min(0.5f)] private float barrierHeight = 1.1f;
        [SerializeField, Min(2f)] private float trafficApproachDistance = 35f;

        private bool awaitingSecondCone;
        private Vector3 firstConePoint;
        private readonly List<GameObject> deployed = new List<GameObject>();

        public bool AwaitingSecondCone => awaitingSecondCone;
        public event System.Action<string> StatusChanged;

        public void PlaceRoadblockPoint()
        {
            if (trunk == null || !trunk.IsHoldingEquipment("traffic_cone"))
            {
                Report("Take a traffic cone from the patrol trunk first.");
                return;
            }
            if (!TryGetGroundPoint(out Vector3 point))
            {
                Report("No suitable road surface found.");
                return;
            }

            if (!awaitingSecondCone)
            {
                if (!trunk.TryDeployHeldEquipmentAt(point, Quaternion.identity, out GameObject firstCone))
                    return;
                deployed.Add(firstCone);
                firstConePoint = point;
                awaitingSecondCone = true;
                Report("First cone placed. Place a second cone across the lane to complete the roadblock.");
                return;
            }

            float width = Vector3.Distance(firstConePoint, point);
            if (width < minimumWidth || width > maximumWidth)
            {
                Report("Roadblock width must be " + minimumWidth.ToString("0") + "–" +
                    maximumWidth.ToString("0") + " metres.");
                return;
            }

            if (!trunk.TryDeployHeldEquipmentAt(point, Quaternion.identity, out GameObject secondCone))
                return;
            deployed.Add(secondCone);
            CreateClosureVolume(firstConePoint, point, width);
            awaitingSecondCone = false;
            Report("Roadblock active. Civilian traffic will stop or request a detour.");
        }

        public void CancelRoadblockPlacement()
        {
            awaitingSecondCone = false;
            Report("Roadblock placement cancelled. Any already placed cone remains in the world.");
        }

        public void ClearRoadblocks()
        {
            for (int i = 0; i < deployed.Count; i++)
                if (deployed[i] != null) Destroy(deployed[i]);
            deployed.Clear();
            awaitingSecondCone = false;
            Report("Roadblocks deployed by this controller have been removed.");
        }

        private bool TryGetGroundPoint(out Vector3 point)
        {
            Transform source = placementOrigin != null ? placementOrigin : officer;
            if (source == null)
            {
                point = default;
                return false;
            }
            Vector3 candidate = source.position + source.forward * placementDistance;
            if (Physics.Raycast(candidate + Vector3.up * 2f, Vector3.down, out RaycastHit hit,
                6f, groundMask, QueryTriggerInteraction.Ignore))
            {
                point = hit.point;
                return true;
            }
            point = default;
            return false;
        }

        private void CreateClosureVolume(Vector3 a, Vector3 b, float width)
        {
            Vector3 across = (b - a).normalized;
            Vector3 roadForward = Vector3.Cross(Vector3.up, across).normalized;
            if (roadForward.sqrMagnitude < 0.01f) roadForward = officer != null ? officer.forward : Vector3.forward;
            Vector3 center = (a + b) * 0.5f;

            GameObject closure = new GameObject("Police_Road_Closure");
            closure.transform.SetPositionAndRotation(center, Quaternion.LookRotation(roadForward, Vector3.up));
            BoxCollider collider = closure.AddComponent<BoxCollider>();
            collider.isTrigger = false;
            RoadClosureBarrier marker = closure.AddComponent<RoadClosureBarrier>();
            marker.Configure(width, barrierDepth, barrierHeight, trafficApproachDistance);
            deployed.Add(closure);

            GameObject tape = new GameObject("Police_Roadblock_Tape");
            tape.transform.SetParent(closure.transform, true);
            LineRenderer line = tape.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.SetPosition(0, a + Vector3.up * barrierHeight);
            line.SetPosition(1, b + Vector3.up * barrierHeight);
            line.startWidth = 0.04f;
            line.endWidth = 0.04f;
            line.numCapVertices = 2;
            if (tapeMaterial != null) line.sharedMaterial = tapeMaterial;
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    Material material = new Material(shader);
                    material.color = new Color(1f, 0.72f, 0.05f, 1f);
                    line.sharedMaterial = material;
                }
            }
        }

        private void Report(string message)
        {
            StatusChanged?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }
    }
}
