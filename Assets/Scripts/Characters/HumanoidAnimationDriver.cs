using UnityEngine;
using UnityEngine.AI;
using MetroPolice.Police;

namespace MetroPolice.Characters
{
    /// <summary>
    /// Bridges gameplay movement and suspect states to a shared Mecanim humanoid controller.
    /// Animation clips and the Animator Controller are authored in Unity, not generated here.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HumanoidAnimationDriver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private NavMeshAgent navMeshAgent;
        [SerializeField] private Rigidbody body;
        [SerializeField] private SuspectBehaviorAI suspect;

        [Header("Animator parameters")]
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private string groundedParameter = "Grounded";
        [SerializeField] private string handsUpParameter = "HandsUp";
        [SerializeField] private string kneelingParameter = "Kneeling";
        [SerializeField] private string detainedParameter = "Detained";
        [SerializeField] private string escortedParameter = "Escorted";
        [SerializeField] private string fleeingParameter = "Fleeing";
        [SerializeField] private string seatedParameter = "Seated";
        [SerializeField] private string turningParameter = "Turning";
        [SerializeField] private bool startSeated;
        [SerializeField, Min(0.1f)] private float maximumMoveSpeed = 5.5f;
        [SerializeField, Min(0f)] private float animationDampTime = 0.12f;

        private int speedHash;
        private int groundedHash;
        private int handsUpHash;
        private int kneelingHash;
        private int detainedHash;
        private int escortedHash;
        private int fleeingHash;
        private int seatedHash;
        private int turningHash;
        private bool hasSpeed;
        private bool hasGrounded;
        private bool hasHandsUp;
        private bool hasKneeling;
        private bool hasDetained;
        private bool hasEscorted;
        private bool hasFleeing;
        private bool hasSeated;
        private bool hasTurning;
        private SuspectState suspectState;
        private Quaternion previousRotation;
        private float turningUntil;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (characterController == null) characterController = GetComponent<CharacterController>();
            if (navMeshAgent == null) navMeshAgent = GetComponent<NavMeshAgent>();
            if (body == null) body = GetComponent<Rigidbody>();
            if (suspect == null) suspect = GetComponent<SuspectBehaviorAI>();

            speedHash = Animator.StringToHash(speedParameter);
            groundedHash = Animator.StringToHash(groundedParameter);
            handsUpHash = Animator.StringToHash(handsUpParameter);
            kneelingHash = Animator.StringToHash(kneelingParameter);
            detainedHash = Animator.StringToHash(detainedParameter);
            escortedHash = Animator.StringToHash(escortedParameter);
            fleeingHash = Animator.StringToHash(fleeingParameter);
            seatedHash = Animator.StringToHash(seatedParameter);
            turningHash = Animator.StringToHash(turningParameter);
            CacheParameters();
            previousRotation = transform.rotation;

            if (suspect != null) suspectState = suspect.State;
        }

        private void Start()
        {
            if (startSeated) SetBool(hasSeated, seatedHash, true);
        }

        private void OnEnable()
        {
            if (suspect != null) suspect.StateChanged += OnSuspectStateChanged;
        }

        private void OnDisable()
        {
            if (suspect != null) suspect.StateChanged -= OnSuspectStateChanged;
        }

        private void Update()
        {
            if (animator == null) return;
            if (characterController == null) characterController = GetComponent<CharacterController>();
            if (navMeshAgent == null) navMeshAgent = GetComponent<NavMeshAgent>();
            if (body == null) body = GetComponent<Rigidbody>();
            if (suspect == null) suspect = GetComponent<SuspectBehaviorAI>();
            if (suspect != null) suspectState = suspect.State;
            Vector3 velocity = Vector3.zero;
            if (characterController != null) velocity = characterController.velocity;
            else if (navMeshAgent != null && navMeshAgent.enabled) velocity = navMeshAgent.velocity;
            else if (body != null) velocity = body.linearVelocity;

            velocity.y = 0f;
            float normalizedSpeed = Mathf.Clamp01(velocity.magnitude / maximumMoveSpeed);
            float turnRate = Quaternion.Angle(previousRotation, transform.rotation) /
                Mathf.Max(Time.deltaTime, 0.001f);
            if (!startSeated && velocity.magnitude < 0.45f && turnRate > 35f)
                turningUntil = Time.time + 0.25f;
            previousRotation = transform.rotation;
            SetBool(hasTurning, turningHash, Time.time < turningUntil);
            if (hasSpeed) animator.SetFloat(speedHash, normalizedSpeed, animationDampTime, Time.deltaTime);
            if (hasGrounded && characterController != null)
                animator.SetBool(groundedHash, characterController.isGrounded);

            ApplySuspectState();
        }

        public void SetSeated(bool seated)
        {
            SetBool(hasSeated, seatedHash, seated);
        }

        public void SetTurning(bool turning)
        {
            SetBool(hasTurning, turningHash, turning);
        }

        private void OnSuspectStateChanged(SuspectState next)
        {
            suspectState = next;
            ApplySuspectState();
        }

        private void ApplySuspectState()
        {
            if (animator == null || suspect == null) return;
            SetBool(hasHandsUp, handsUpHash,
                suspectState == SuspectState.HandsVisible || suspectState == SuspectState.FacingAway);
            SetBool(hasKneeling, kneelingHash, suspectState == SuspectState.Kneeling);
            SetBool(hasDetained, detainedHash,
                suspectState == SuspectState.Detained ||
                suspectState == SuspectState.AtStation || suspectState == SuspectState.Booked);
            SetBool(hasEscorted, escortedHash, suspectState == SuspectState.Escorted);
            SetBool(hasFleeing, fleeingHash, suspectState == SuspectState.Fleeing);
            SetBool(hasSeated, seatedHash, suspectState == SuspectState.Transported);
        }

        private void SetBool(bool available, int hash, bool value)
        {
            if (available) animator.SetBool(hash, value);
        }

        private void CacheParameters()
        {
            if (animator == null) return;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == speedHash && parameter.type == AnimatorControllerParameterType.Float) hasSpeed = true;
                else if (parameter.nameHash == groundedHash && parameter.type == AnimatorControllerParameterType.Bool) hasGrounded = true;
                else if (parameter.nameHash == handsUpHash && parameter.type == AnimatorControllerParameterType.Bool) hasHandsUp = true;
                else if (parameter.nameHash == kneelingHash && parameter.type == AnimatorControllerParameterType.Bool) hasKneeling = true;
                else if (parameter.nameHash == detainedHash && parameter.type == AnimatorControllerParameterType.Bool) hasDetained = true;
                else if (parameter.nameHash == escortedHash && parameter.type == AnimatorControllerParameterType.Bool) hasEscorted = true;
                else if (parameter.nameHash == fleeingHash && parameter.type == AnimatorControllerParameterType.Bool) hasFleeing = true;
                else if (parameter.nameHash == seatedHash && parameter.type == AnimatorControllerParameterType.Bool) hasSeated = true;
                else if (parameter.nameHash == turningHash && parameter.type == AnimatorControllerParameterType.Bool) hasTurning = true;
            }
        }
    }
}
