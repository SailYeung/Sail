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