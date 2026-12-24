using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Runtime road-closure volume used by traffic braking and road-graph detours.
    /// Attach to a solid BoxCollider spanning the blocked roadway.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RoadClosureBarrier : MonoBehaviour
    {
        private static readonly List<RoadClosureBarrier> Active = new List<RoadClosureBarrier>();
        public static int Revision { get; private set; }
        [SerializeField, Min(0.5f)] private float trafficDetectionRadius = 3.5f;
        [SerializeField, Min(0.5f)] private float detectionDistance = 32f;

        public static IReadOnlyList<RoadClosureBarrier> ActiveBarriers => Active;
        public float TrafficDetectionRadius => trafficDetectionRadius;
        public float DetectionDistance => detectionDistance;

        private void Awake()
        {
            Collider ownCollider = GetComponent<Collider>();
            ownCollider.isTrigger = false;
        }

        public void Configure(float width, float depth, float height, float approachDistance)
        {
            trafficDetectionRadius = Mathf.Max(0.5f, width * 0.5f);
            detectionDistance = Mathf.Max(0.5f, approachDistance);
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null)
            {
                box.isTrigger = false;
                box.size = new Vector3(Mathf.Max(1f, width), Mathf.Max(0.5f, height),
                    Mathf.Max(0.3f, depth));
                box.center = new Vector3(0f, height * 0.5f, 0f);
            }
        }

        private void OnEnable()
        {
            if (!Active.Contains(this)) { Active.Add(this); Revision++; }
        }

        private void OnDisable() { if (Active.Remove(this)) Revision++; }
        private void OnDestroy() { if (Active.Remove(this)) Revision++; }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, trafficDetectionRadius);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * detectionDistance);
        }
    }
}
