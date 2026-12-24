using UnityEngine;
using System.Collections.Generic;
using MetroPolice.UI;

namespace MetroPolice.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    public class PoliceVehicleController : MonoBehaviour
    {
        private static readonly List<PoliceVehicleController> Active = new List<PoliceVehicleController>();
        public static IReadOnlyList<PoliceVehicleController> ActivePatrolVehicles => Active;
        [Header("Input")]
        [SerializeField] private MobileJoystick steeringJoystick;
        [SerializeField] private MobileActionButton throttleButton;
        [SerializeField] private MobileActionButton brakeButton;
        [SerializeField] private MobileActionButton handbrakeButton;

        [Header("Vehicle tuning")]
        [SerializeField] private float acceleration = 8f;
        [SerializeField] private float reverseAcceleration = 4f;
        [SerializeField] private float maxSpeed = 28f;
        [SerializeField] private float steeringRate = 65f;
        [SerializeField] private float brakeStrength = 12f;

        [Header("Emergency equipment")]
        [SerializeField] private Light[] emergencyLights;
        [SerializeField] private AudioSource sirenAudio;

        private Rigidbody body;
        private bool sirenOn;
        private bool emergencyLightsOn;

        public bool IsSirenOn => sirenOn;
        public bool AreEmergencyLightsOn => emergencyLightsOn;
        public Vector3 Velocity => body != null ? body.linearVelocity : Vector3.zero;

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass = new Vector3(0f, -0.45f, 0.05f);
        }

        private void FixedUpdate()
        {
            float steer = steeringJoystick != null ? steeringJoystick.Value.x : 0f;
            bool throttle = throttleButton != null && throttleButton.IsPressed;
            bool brake = brakeButton != null && brakeButton.IsPressed;
            bool handbrake = handbrakeButton != null && handbrakeButton.IsPressed;

#if UNITY_EDITOR || UNITY_STANDALONE
            steer = Input.GetAxis("Horizontal");
            throttle = Input.GetKey(KeyCode.W);
            brake = Input.GetKey(KeyCode.S);
            handbrake = Input.GetKey(KeyCode.Space);
#endif

            float forwardSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
            if (throttle && forwardSpeed < maxSpeed)
                body.AddForce(transform.forward * acceleration, ForceMode.Acceleration);
            if (brake && forwardSpeed > 0.5f)
                body.AddForce(-transform.forward * brakeStrength, ForceMode.Acceleration);
            else if (brake && forwardSpeed <= 0.5f)
                body.AddForce(-transform.forward * reverseAcceleration, ForceMode.Acceleration);

            float speedFactor = Mathf.Clamp01(body.linearVelocity.magnitude / 3f);
            if (Mathf.Abs(steer) > 0.01f && speedFactor > 0.02f)
            {
                float direction = forwardSpeed >= 0f ? 1f : -1f;
                Quaternion turn = Quaternion.Euler(0f, steer * steeringRate * speedFactor * direction * Time.fixedDeltaTime, 0f);
                body.MoveRotation(body.rotation * turn);
            }

            if (handbrake)
                body.linearVelocity *= 0.97f;
        }

        public void ToggleEmergencyLights()
        {
            if (emergencyLights == null || emergencyLights.Length == 0) return;
            emergencyLightsOn = !emergencyLightsOn;
            foreach (var light in emergencyLights)
                if (light != null) light.enabled = emergencyLightsOn;
        }

        public void ToggleSiren()
        {
            sirenOn = !sirenOn;
            if (sirenAudio == null) return;
            if (sirenOn) sirenAudio.Play();
            else sirenAudio.Stop();
        }
    }
}
