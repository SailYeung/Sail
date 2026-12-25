using UnityEngine;

namespace MetroPolice.Emergency
{
    public enum MedicalCondition { Injured, Critical, Deceased, Stabilized, Transported, Examined }

    /// <summary>Lightweight incident-patient state used by EMS and coroner callouts.</summary>
    [DisallowMultipleComponent]
    public sealed class MedicalPatient : MonoBehaviour
    {
        [SerializeField] private MedicalCondition condition = MedicalCondition.Injured;
        [SerializeField] private string patientId = "PATIENT-001";
        public MedicalCondition Condition => condition;
        public string PatientId => patientId;
        public bool RequiresMedicalAttention =>
            condition == MedicalCondition.Injured || condition == MedicalCondition.Critical;
        public bool IsDeceased => condition == MedicalCondition.Deceased;

        public void Configure(string id, MedicalCondition initialCondition)
        {
            patientId = string.IsNullOrWhiteSpace(id) ? "PATIENT-001" : id;
            condition = initialCondition;
        }

        public bool Stabilize()
        {
            if (!RequiresMedicalAttention) return false;
            condition = MedicalCondition.Stabilized;
            return true;
        }

        public bool Transport()
        {
            if (condition != MedicalCondition.Stabilized && condition != MedicalCondition.Critical)
                return false;
            condition = MedicalCondition.Transported;
            return true;
        }

        public bool Examine()
        {
            if (!IsDeceased) return false;
            condition = MedicalCondition.Examined;
            return true;
        }
    }
}
