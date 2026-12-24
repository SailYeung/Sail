using UnityEngine;
using MetroPolice.UI;

namespace MetroPolice.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonMobileController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private MobileJoystick movementJoystick;
        [SerializeField] private MobileActionButton sprintButton;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float sprintSpeed = 5.2f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float gravity = -20f;

        private CharacterController controller;
        private Vector3 verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            Vector2 input = movementJoystick != null ? movementJoystick.Value : Vector2.zero;
#if UNITY_EDITOR || UNITY_STANDALONE
            // Keyboard is only a fallback when no virtual joystick is assigned.
            // When the joystick exists, it remains the active movement control.
            if (movementJoystick == null)
                input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
            Move(input);
        }

        private void Move(Vector2 input)
        {
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 direction = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
            bool sprint = sprintButton != null && sprintButton.IsPressed;
            float speed = sprint ? sprintSpeed : walkSpeed;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            if (controller.isGrounded && verticalVelocity.y < 0f)
                verticalVelocity.y = -2f;

            verticalVelocity.y += gravity * Time.deltaTime;
            Vector3 motion = direction * speed + verticalVelocity;
            controller.Move(motion * Time.deltaTime);
        }
    }
}
