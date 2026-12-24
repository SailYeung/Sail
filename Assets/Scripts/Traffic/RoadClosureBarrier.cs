using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Traffic
{
    /// <summary>
    /// Marks a deployed physical road closure so civilian traffic can stop before it.
    /// Attach to a barrier prefab with a non-trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RoadClosureBarrier : MonoBehaviour
    {
        private static readonly List<RoadClosureBarrier> Active = new List<RoadClosureBarrier>();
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

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void OnDestroy()
        {
            Active.Remove(this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, trafficDetectionRadius);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * detectionDistance);
        }
    }
}
