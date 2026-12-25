using System;
using UnityEngine;

namespace MetroPolice.Traffic
{
    public enum DriverLicenseStatus
    {
        Valid,
        Expired,
        Suspended,
        Revoked
    }

    /// <summary>
    /// Configurable civilian identity and vehicle-document data for traffic-stop
    /// gameplay. This is fictional game data, not a real records lookup.
    /// </summary>
    public class CivilianDriverProfile : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string driverName = "Jordan Miller";
        [SerializeField] private string dateOfBirth = "1994-06-18";
        [SerializeField] private string licenseNumber = "D-1048-5521";
        [SerializeField] private DriverLicenseStatus licenseStatus = DriverLicenseStatus.Valid;

        [Header("Vehicle documents")]
        [SerializeField] private bool registrationValid = true;
        [SerializeField] private bool insuranceValid = true;
        [SerializeField] private string vehicleDescription = "Blue four-door sedan";
        [SerializeField] private string plateNumber = "MPC-4821";

        [Header("Scenario flags")]
        [SerializeField] private bool activeWarrant;
        [SerializeField] private bool vehicleFlagged;

        public string DriverName => driverName;
        public string DateOfBirth => dateOfBirth;
        public string LicenseNumber => licenseNumber;
        public DriverLicenseStatus LicenseStatus => licenseStatus;
        public bool RegistrationValid => registrationValid;
        public bool InsuranceValid => insuranceValid;
        public string VehicleDescription => vehicleDescription;
        public string PlateNumber => plateNumber;
        public bool ActiveWarrant => activeWarrant;
        public bool VehicleFlagged => vehicleFlagged;

        private static readonly string[] FirstNames =
        {
            "Alex", "Jordan", "Taylor", "Morgan", "Casey", "Riley", "Cameron", "Drew",
            "Avery", "Jamie", "Logan", "Parker", "Reese", "Sam", "Elliot", "Quinn"
        };
        private static readonly string[] LastNames =
        {
            "Miller", "Johnson", "Davis", "Wilson", "Brown", "Taylor", "Anderson",
            "Thomas", "Jackson", "White", "Harris", "Martin", "Thompson", "Garcia"
        };

        public void GenerateRandomRecord()
        {
            driverName = FirstNames[UnityEngine.Random.Range(0, FirstNames.Length)] + " " +
                LastNames[UnityEngine.Random.Range(0, LastNames.Length)];
            int year = UnityEngine.Random.Range(1965, 2005);
            int month = UnityEngine.Random.Range(1, 13);
            int day = UnityEngine.Random.Range(1, 29);
            dateOfBirth = year.ToString("0000") + "-" + month.ToString("00") + "-" + day.ToString("00");
            licenseNumber = "D-" + UnityEngine.Random.Range(1000, 9999) + "-" + UnityEngine.Random.Range(1000, 9999);
            plateNumber = "MPC-" + UnityEngine.Random.Range(1000, 9999);
            licenseStatus = UnityEngine.Random.value < 0.94f ? DriverLicenseStatus.Valid :
                (DriverLicenseStatus)UnityEngine.Random.Range(1, 4);
            registrationValid = UnityEngine.Random.value >= 0.04f;
            insuranceValid = UnityEngine.Random.value >= 0.08f;
            activeWarrant = UnityEngine.Random.value < 0.025f;
            vehicleFlagged = UnityEngine.Random.value < 0.02f;
            vehicleDescription = new[] { "Blue four-door sedan", "Black sport utility vehicle",
                "Silver compact sedan", "White two-door coupe", "Red pickup truck" }[
                UnityEngine.Random.Range(0, 5)];
        }

        public string GreetingResponse()
        {
            return "Good afternoon, officer. How can I help you?";
        }

        public string BuildDocumentCheckSummary()
        {
            return "Driver: " + driverName +
                   "; DOB: " + dateOfBirth +
                   "; license: " + licenseStatus +
                   "; registration: " + (registrationValid ? "valid" : "invalid") +
                   "; insurance: " + (insuranceValid ? "valid" : "invalid") +
                   "; vehicle: " + vehicleDescription +
                   "; plate: " + plateNumber +
                   "; warrant alert: " + (activeWarrant ? "present" : "none") +
                   "; vehicle alert: " + (vehicleFlagged ? "present" : "none") + ".";
        }
    }
}