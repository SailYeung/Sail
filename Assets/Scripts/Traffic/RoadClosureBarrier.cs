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
        private Vector3 lastPosition;
        private Quaternion lastRotation;
        private Vector3 lastScale;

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
            float nextRadius = Mathf.Max(0.5f, width * 0.5f);
            float nextDetectionDistance = Mathf.Max(0.5f, approachDistance);
            BoxCollider box = GetComponent<BoxCollider>();
            Vector3 nextSize = new Vector3(Mathf.Max(1f, width), Mathf.Max(0.5f, height),
                Mathf.Max(0.3f, depth));
            Vector3 nextCenter = new Vector3(0f, height * 0.5f, 0f);
            bool changed = !Mathf.Approximately(trafficDetectionRadius, nextRadius) ||
                !Mathf.Approximately(detectionDistance, nextDetectionDistance);
            if (box != null)
            {
                changed |= (box.size - nextSize).sqrMagnitude > 0.0001f ||
                    (box.center - nextCenter).sqrMagnitude > 0.0001f || box.isTrigger;
                box.isTrigger = false;
                box.size = nextSize;
                box.center = nextCenter;
            }
            trafficDetectionRadius = nextRadius;
            detectionDistance = nextDetectionDistance;
            if (changed && isActiveAndEnabled) Revision++;
        }

        private void OnEnable()
        {
            if (!Active.Contains(this))
            {
                Active.Add(this);
                Revision++;
            }
            CaptureTransform();
        }

        private void LateUpdate()
        {
            // Moving or scaling a deployed barrier changes which graph routes are valid.
            if ((transform.position - lastPosition).sqrMagnitude > 0.0001f ||
                Quaternion.Angle(transform.rotation, lastRotation) > 0.1f ||
                (transform.lossyScale - lastScale).sqrMagnitude > 0.0001f)
            {
                Revision++;
                CaptureTransform();
            }
        }

        private void CaptureTransform()
        {
            lastPosition = transform.position;
            lastRotation = transform.rotation;
            lastScale = transform.lossyScale;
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
