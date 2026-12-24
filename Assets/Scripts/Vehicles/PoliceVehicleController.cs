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
        [SerializeField, Min(1f)] private float maxReverseSpeed = 12f;
        [SerializeField, Range(0f, 12f)] private float lateralGrip = 5f;
        [SerializeField, Min(0.05f)] private float emergencyFlashInterval = 0.18f;

        private float emergencyFlashTimer;
        private bool emergencyFlashPhase;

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
            if (steeringJoystick == null) steer = Input.GetAxis("Horizontal");
            if (throttleButton == null) throttle = Input.GetKey(KeyCode.W);
            if (brakeButton == null) brake = Input.GetKey(KeyCode.S);
            if (handbrakeButton == null) handbrake = Input.GetKey(KeyCode.Space);
#endif

            float forwardSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
            if (throttle && forwardSpeed < maxSpeed)
                body.AddForce(transform.forward * acceleration, ForceMode.Acceleration);
            if (brake)
            {
                if (forwardSpeed > 0.5f)
                    body.AddForce(-transform.forward * brakeStrength, ForceMode.Acceleration);
                else if (forwardSpeed < -0.5f)
                    body.AddForce(transform.forward * brakeStrength, ForceMode.Acceleration);
                else
                    body.AddForce(-transform.forward * reverseAcceleration, ForceMode.Acceleration);
            }

            float speedFactor = Mathf.Clamp01(body.linearVelocity.magnitude / 3f);
            if (Mathf.Abs(steer) > 0.01f && speedFactor > 0.02f)
            {
                float direction = forwardSpeed >= 0f ? 1f : -1f;
                Quaternion turn = Quaternion.Euler(0f, steer * steeringRate * speedFactor * direction * Time.fixedDeltaTime, 0f);
                body.MoveRotation(body.rotation * turn);
            }

            Vector3 localVelocity = transform.InverseTransformDirection(body.linearVelocity);
            if (Mathf.Abs(localVelocity.x) > 0.05f)
                body.AddForce(-transform.right * localVelocity.x * lateralGrip, ForceMode.Acceleration);

            Vector3 forwardVelocity = Vector3.Project(body.linearVelocity, transform.forward);
            float forwardLimit = forwardSpeed >= 0f ? maxSpeed : maxReverseSpeed;
            if (forwardVelocity.magnitude > forwardLimit)
                body.linearVelocity += forwardVelocity.normalized * (forwardLimit - forwardVelocity.magnitude);

            if (handbrake)
                body.linearVelocity *= 0.97f;
        }

        private void Update()
        {
            if (!emergencyLightsOn || emergencyLights == null) return;
            emergencyFlashTimer += Time.deltaTime;
            if (emergencyFlashTimer < emergencyFlashInterval) return;
            emergencyFlashTimer = 0f;
            emergencyFlashPhase = !emergencyFlashPhase;
            for (int i = 0; i < emergencyLights.Length; i++)
                if (emergencyLights[i] != null)
                    emergencyLights[i].enabled = (i % 2 == 0) == emergencyFlashPhase;
        }

        public void ToggleEmergencyLights()
        {
            if (emergencyLights == null || emergencyLights.Length == 0) return;
            emergencyLightsOn = !emergencyLightsOn;
            emergencyFlashTimer = 0f;
            emergencyFlashPhase = false;
            for (int i = 0; i < emergencyLights.Length; i++)
                if (emergencyLights[i] != null)
                    emergencyLights[i].enabled = emergencyLightsOn && i % 2 == 0;
        }

        public void ToggleSiren()
        {
            sirenOn = !sirenOn;
            if (sirenAudio == null) sirenAudio = gameObject.AddComponent<AudioSource>();
            if (sirenAudio.clip == null) sirenAudio.clip = CreateProceduralSiren();
            sirenAudio.loop = true;
            sirenAudio.volume = 0.22f;
            sirenAudio.spatialBlend = 1f;
            sirenAudio.minDistance = 5f;
            sirenAudio.maxDistance = 120f;
            if (sirenOn) sirenAudio.Play();
            else sirenAudio.Stop();
        }

        private static AudioClip CreateProceduralSiren()
        {
            const int sampleRate = 22050;
            const float duration = 3f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float sweep = 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2f * 0.8f);
                float frequency = Mathf.Lerp(620f, 1120f, sweep);
                float phase = time * frequency * Mathf.PI * 2f;
                float envelope = 0.72f + 0.12f * Mathf.Sin(time * Mathf.PI * 2f * 1.6f);
                samples[i] = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.12f) * envelope;
            }
            AudioClip clip = AudioClip.Create("METRO_POLICE_Procedural_Siren", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
