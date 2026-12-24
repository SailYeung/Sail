using UnityEngine;

/// <summary>
/// Lightweight arcade-style bus controller for the first playable prototype.
/// Mobile UI can call the Set* methods; no legacy Input Manager dependency.
/// Attach to the bus root with a Rigidbody.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class BusController : MonoBehaviour
{
    [Header("Drive")]
    [SerializeField] private float forwardAcceleration = 5.5f;
    [SerializeField] private float reverseAcceleration = 2.5f;
    [SerializeField] private float serviceBrake = 9f;
    [SerializeField] private float maxForwardSpeedKph = 85f;
    [SerializeField] private float maxReverseSpeedKph = 18f;
    [SerializeField] private float rollingResistance = 0.7f;

    [Header("Steering")]
    [SerializeField] private float maxSteerDegreesPerSecond = 48f;
    [SerializeField] private float steeringResponse = 3.5f;
    [SerializeField] private float highSpeedSteerFactor = 0.45f;
    [SerializeField] private Transform steeringWheel;
    [SerializeField] private Transform frontLeftWheelVisual;
    [SerializeField] private Transform frontRightWheelVisual;
    [SerializeField] private float wheelVisualAngle = 28f;

    [Header("Stability")]
    [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.55f, 0.1f);
    [SerializeField] private float lateralStability = 2.0f;

    private Rigidbody body;
    private float throttle;
    private float brake;
    private float steer;
    private float currentSteerAngle;
    private float steeringWheelAngle;
    private Quaternion steeringWheelBaseRotation;
    private Quaternion frontLeftBaseRotation;
    private Quaternion frontRightBaseRotation;

    public float SpeedKph { get; private set; }
    public bool IsReversing => Vector3.Dot(body.velocity, transform.forward) < -0.5f;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (steeringWheel != null) steeringWheelBaseRotation = steeringWheel.localRotation;
        if (frontLeftWheelVisual != null) frontLeftBaseRotation = frontLeftWheelVisual.localRotation;
        if (frontRightWheelVisual != null) frontRightBaseRotation = frontRightWheelVisual.localRotation;
        body.centerOfMass = centerOfMassOffset;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    public void SetThrottle(float value) => throttle = Mathf.Clamp01(value);
    public void SetBrake(float value) => brake = Mathf.Clamp01(value);
    public void SetSteering(float value) => steer = Mathf.Clamp(value, -1f, 1f);

    public void ReleaseAllControls()
    {
        throttle = 0f;
        brake = 0f;
        steer = 0f;
    }

    private void FixedUpdate()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(body.velocity);
        float forwardSpeed = localVelocity.z;
        SpeedKph = body.velocity.magnitude * 3.6f;

        float acceleration = forwardSpeed >= -0.2f ? forwardAcceleration : reverseAcceleration;
        if (throttle > 0f)
        {
            float speedLimit = forwardSpeed >= -0.2f
                ? maxForwardSpeedKph / 3.6f
                : maxReverseSpeedKph / 3.6f;

            if (Mathf.Abs(forwardSpeed) < speedLimit)
                body.AddForce(transform.forward * (throttle * acceleration), ForceMode.Acceleration);
        }

        if (brake > 0f)
        {
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(body.velocity, Vector3.up);
            body.AddForce(-horizontalVelocity.normalized * (brake * serviceBrake), ForceMode.Acceleration);
        }
        else if (throttle < 0.01f)
        {
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(body.velocity, Vector3.up);
            body.AddForce(-horizontalVelocity * rollingResistance, ForceMode.Acceleration);
        }

        float speed01 = Mathf.Clamp01(SpeedKph / 80f);
        float speedSteerScale = Mathf.Lerp(1f, highSpeedSteerFactor, speed01);
        float targetAngle = steer * maxSteerDegreesPerSecond * speedSteerScale;
        currentSteerAngle = Mathf.MoveTowards(
            currentSteerAngle, targetAngle, steeringResponse * maxSteerDegreesPerSecond * Time.fixedDeltaTime);

        float yawRate = currentSteerAngle * Mathf.Deg2Rad * Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 3f);
        float direction = forwardSpeed >= 0f ? 1f : -1f;
        body.MoveRotation(body.rotation * Quaternion.Euler(0f, yawRate * Mathf.Rad2Deg * direction * Time.fixedDeltaTime, 0f));

        // Mild lateral damping helps the prototype feel stable before wheel-collider physics is added.
        Vector3 lateralVelocity = transform.right * localVelocity.x;
        body.AddForce(-lateralVelocity * lateralStability, ForceMode.Acceleration);

        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (steeringWheel != null)
        {
            steeringWheelAngle = Mathf.Lerp(steeringWheelAngle, -steer * 420f, Time.fixedDeltaTime * 8f);
            steeringWheel.localRotation = steeringWheelBaseRotation * Quaternion.Euler(0f, 0f, steeringWheelAngle);
        }

        float visualSteer = Mathf.Clamp(currentSteerAngle, -wheelVisualAngle, wheelVisualAngle);
        if (frontLeftWheelVisual != null)
            frontLeftWheelVisual.localRotation = frontLeftBaseRotation * Quaternion.Euler(0f, visualSteer, 0f);
        if (frontRightWheelVisual != null)
            frontRightWheelVisual.localRotation = frontRightBaseRotation * Quaternion.Euler(0f, visualSteer, 0f);
    }
}
