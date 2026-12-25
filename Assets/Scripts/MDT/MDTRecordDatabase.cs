using System;
using System.Collections.Generic;
using UnityEngine;
using MetroPolice.Traffic;

namespace MetroPolice.MDT
{
    /// <summary>Fictional game records only; no real police database connection.</summary>
    public class MDTRecordDatabase : MonoBehaviour
    {
        [SerializeField] private List<CivilianDriverProfile> records = new List<CivilianDriverProfile>();
        public IReadOnlyList<CivilianDriverProfile> Records => records;

        public void RefreshFromScene()
        {
            records.RemoveAll(record => record == null);
            CivilianDriverProfile[] sceneRecords =
                FindObjectsByType<CivilianDriverProfile>(FindObjectsSortMode.None);
            for (int i = 0; i < sceneRecords.Length; i++)
            {
                CivilianDriverProfile record = sceneRecords[i];
                if (record != null && !records.Contains(record)) records.Add(record);
            }
        }

        public CivilianDriverProfile FindByPlate(string plate)
        {
            if (string.IsNullOrWhiteSpace(plate)) return null;
            string query = Normalize(plate);
            return records.Find(r => r != null && Normalize(r.PlateNumber) == query);
        }

        public CivilianDriverProfile FindByLicenseNumber(string licenseNumber)
        {
            if (string.IsNullOrWhiteSpace(licenseNumber)) return null;
            string query = Normalize(licenseNumber);
            return records.Find(r => r != null && Normalize(r.LicenseNumber) == query);
        }

        public List<CivilianDriverProfile> FindByDriverName(string name)
        {
            var matches = new List<CivilianDriverProfile>();
            if (string.IsNullOrWhiteSpace(name)) return matches;
            foreach (var record in records)
                if (record != null && record.DriverName.IndexOf(name.Trim(),
                    StringComparison.OrdinalIgnoreCase) >= 0) matches.Add(record);
            return matches;
        }

        private static string Normalize(string value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty :
            value.Replace(" ", "").Replace("-", "").ToUpperInvariant();
    }
}