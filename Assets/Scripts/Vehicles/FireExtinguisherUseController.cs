using UnityEngine;

namespace MetroPolice.Vehicles
{
    /// <summary>
    /// Simple held-extinguisher spray presentation. Connect BeginSpray/EndSpray
    /// to a press-and-hold mobile action button.
    /// </summary>
    public sealed class FireExtinguisherUseController : MonoBehaviour
    {
        [SerializeField] private PoliceVehicleTrunkController trunk;
        [SerializeField] private ParticleSystem dischargeParticles;
        [SerializeField] private AudioSource dischargeAudio;
        [SerializeField] private string equipmentId = "fire_extinguisher";
        [SerializeField, Min(0f)] private float maximumSprayDuration = 18f;

        public bool IsSpraying { get; private set; }
        public float RemainingSprayTime { get; private set; }
        public event System.Action<float> SprayTimeChanged;

        private void Awake()
        {
            RemainingSprayTime = maximumSprayDuration;
            if (dischargeParticles != null) dischargeParticles.Stop(true,
                ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (!IsSpraying) return;
            RemainingSprayTime = Mathf.Max(0f, RemainingSprayTime - Time.deltaTime);
            SprayTimeChanged?.Invoke(RemainingSprayTime);
            if (RemainingSprayTime <= 0f) EndSpray();
        }

        public void BeginSpray()
        {
            if (IsSpraying || RemainingSprayTime <= 0f) return;
            if (trunk == null || !trunk.IsHoldingEquipment(equipmentId)) return;

            IsSpraying = true;
            if (dischargeParticles != null) dischargeParticles.Play();
            if (dischargeAudio != null) dischargeAudio.Play();
        }

        public void EndSpray()
        {
            if (!IsSpraying) return;
            IsSpraying = false;
            if (dischargeParticles != null)
                dischargeParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (dischargeAudio != null) dischargeAudio.Stop();
        }

        public void RefillCanister()
        {
            if (IsSpraying) EndSpray();
            RemainingSprayTime = maximumSprayDuration;
            SprayTimeChanged?.Invoke(RemainingSprayTime);
        }

        private void OnDisable()
        {
            EndSpray();
        }
    }
}
