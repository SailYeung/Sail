using System;
using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Traffic;

namespace MetroPolice.MDT
{
    /// <summary>Player-operated MDT. UI calls these methods explicitly.</summary>
    public class MDTTerminalController : MonoBehaviour
    {
        [SerializeField] private MDTRecordDatabase database;
        public event Action<string> QueryCompleted;
        public event Action<string> QueryRejected;

        public void SearchPlate(string plate)
        {
            if (!Ready()) return;
            PublishSingle("LICENSE PLATE", plate, database.FindByPlate(plate));
        }

        public void SearchDriverLicense(string licenseNumber)
        {
            if (!Ready()) return;
            PublishSingle("DRIVER LICENSE", licenseNumber,
                database.FindByLicenseNumber(licenseNumber));
        }

        public void SearchDriverName(string name)
        {
            if (!Ready()) return;
            if (string.IsNullOrWhiteSpace(name)) { Reject("Enter a driver name."); return; }
            List<CivilianDriverProfile> matches = database.FindByDriverName(name);
            if (matches.Count == 0) { Publish("No matching driver record found."); return; }
            string result = "DRIVER NAME QUERY: " + name.Trim() + " | MATCHES: " + matches.Count + "\n";
            foreach (var record in matches)
                result += FormatRecord(record) + "\n--------------------\n";
            Publish(result.TrimEnd());
        }

        private void PublishSingle(string type, string query, CivilianDriverProfile record)
        {
            if (string.IsNullOrWhiteSpace(query)) { Reject("Enter a search value."); return; }
            Publish(record == null
                ? type + " QUERY: " + query.Trim() + "\nNo matching record found."
                : type + " QUERY: " + query.Trim() + "\n" + FormatRecord(record));
        }

        private static string FormatRecord(CivilianDriverProfile r)
        {
            return "NAME: " + r.DriverName +
                "\nDOB: " + r.DateOfBirth +
                "\nLICENSE: " + r.LicenseNumber +
                "\nLICENSE STATUS: " + r.LicenseStatus +
                "\nPLATE: " + r.PlateNumber +
                "\nVEHICLE: " + r.VehicleDescription +
                "\nREGISTRATION: " + (r.RegistrationValid ? "VALID" : "INVALID") +
                "\nINSURANCE: " + (r.InsuranceValid ? "VALID" : "INVALID") +
                "\nWARRANT ALERT: " + (r.ActiveWarrant ? "YES" : "NO") +
                "\nVEHICLE FLAG: " + (r.VehicleFlagged ? "YES" : "NO");
        }

        private bool Ready()
        {
            if (database != null) { database.RefreshFromScene(); return true; }
            Reject("MDT database reference is not assigned.");
            return false;
        }

        private void Publish(string message)
        {
            QueryCompleted?.Invoke(message);
            Debug.Log("[METRO POLICE MDT]\n" + message, this);
        }

        private void Reject(string message)
        {
            QueryRejected?.Invoke(message);
            Debug.LogWarning("[METRO POLICE MDT] " + message, this);
        }
    }
}