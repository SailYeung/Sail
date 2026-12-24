using UnityEngine;

namespace MetroPolice.Traffic
{
    /// <summary>Place at the stop line for one approach and assign its controlling signal.</summary>
    public sealed class TrafficStopLine : MonoBehaviour
    {
        [SerializeField] private TrafficSignalController signal;
        [SerializeField, Min(1f)] private float detectionRadius = 18f;

        public TrafficSignalController Signal => signal;
        public float DetectionRadius => detectionRadius;
        public Vector3 ApproachDirection => transform.forward;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
            Gizmos.DrawLine(transform.position - transform.right * 5f,
                transform.position + transform.right * 5f);
        }
    }
}
