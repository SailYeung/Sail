using UnityEngine;
using MetroPolice.UI;

namespace MetroPolice.Player
{
    public class ThirdPersonCameraRig : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform followTarget;
        [SerializeField] private Transform firstPersonTarget;
        [SerializeField] private Camera controlledCamera;
        [SerializeField] private MobileLookArea lookArea;

        [Header("Camera")]
        [SerializeField] private float distance = 4.2f;
        [SerializeField] private float height = 1.6f;
        [SerializeField] private float lookSensitivity = 2.2f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float followSharpness = 14f;
        [Header("Camera collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField, Min(0.05f)] private float collisionRadius = 0.2f;
        [SerializeField, Min(0.01f)] private float collisionPadding = 0.12f;

        private float yaw;
        private float pitch = 12f;
        private bool firstPerson;

        private void Awake()
        {
            if (controlledCamera == null) controlledCamera = Camera.main;
            if (followTarget != null) yaw = followTarget.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (controlledCamera == null || followTarget == null) return;

            Vector2 look = lookArea != null ? lookArea.LookDelta : Vector2.zero;
#if UNITY_EDITOR || UNITY_STANDALONE
            look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 4f;
#endif
            yaw += look.x * lookSensitivity;
            pitch = Mathf.Clamp(pitch - look.y * lookSensitivity, minPitch, maxPitch);

            if (firstPerson && firstPersonTarget != null)
            {
                controlledCamera.transform.position = Vector3.Lerp(
                    controlledCamera.transform.position,
                    firstPersonTarget.position,
                    Time.deltaTime * followSharpness);
                controlledCamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
                return;
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = followTarget.position + Vector3.up * height;
            Vector3 desiredPosition = pivot - rotation * Vector3.forward * distance;
            Vector3 cameraOffset = desiredPosition - pivot;
            float cameraDistance = cameraOffset.magnitude;
            if (cameraDistance > 0.001f && Physics.SphereCast(pivot, collisionRadius,
                cameraOffset / cameraDistance, out RaycastHit hit, cameraDistance,
                collisionMask, QueryTriggerInteraction.Ignore))
                desiredPosition = hit.point + hit.normal * collisionPadding;
            controlledCamera.transform.position = Vector3.Lerp(
                controlledCamera.transform.position,
                desiredPosition,
                Time.deltaTime * followSharpness);
            controlledCamera.transform.rotation = Quaternion.LookRotation(pivot - controlledCamera.transform.position, Vector3.up);
        }

        public void SetFollowTarget(Transform target)
        {
            if (target == null) return;
            followTarget = target;
            yaw = target.eulerAngles.y;
        }

        public void SetFirstPersonTarget(Transform target)
        {
            firstPersonTarget = target;
        }

        public void ToggleCameraMode()
        {
            firstPerson = !firstPerson;
        }

        public void SetThirdPerson()
        {
            firstPerson = false;
        }

        public void SetFirstPerson()
        {
            if (firstPersonTarget != null) firstPerson = true;
        }
    }
}
