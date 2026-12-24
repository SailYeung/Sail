using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroPolice.Support
{
    public class BackupRequestManager : MonoBehaviour
    {
        [SerializeField] private BackupUnitAI backupPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform returnPoint;
        [SerializeField, Min(1)] private int maximumUnits = 3;

        private readonly List<BackupUnitAI> units = new List<BackupUnitAI>();
        private int spawnIndex;

        public IReadOnlyList<BackupUnitAI> Units => units;
        public event Action<string> BackupMessage;
        public event Action<BackupUnitAI> UnitDispatched;

        public BackupUnitAI RequestBackup(Vector3 scenePosition)
        {
            units.RemoveAll(unit => unit == null);
            if (backupPrefab == null || spawnPoints == null || spawnPoints.Length == 0)
            {
                Notify("Backup is not configured in this scene.");
                return null;
            }
            BackupUnitAI unit = units.Find(candidate =>
                candidate != null && candidate.State == BackupUnitState.Available);

            if (unit == null)
            {
                if (units.Count >= maximumUnits)
                {
                    Notify("All backup units are currently assigned.");
                    return null;
                }

                Transform spawn = spawnPoints[spawnIndex % spawnPoints.Length];
                spawnIndex++;
                unit = Instantiate(backupPrefab, spawn.position, spawn.rotation);
                units.Add(unit);
            }

            unit.RespondTo(scenePosition, playerTransform);
            UnitDispatched?.Invoke(unit);
            Notify("Backup unit dispatched.");
            return unit;
        }

        public void RequestBackupToPlayer()
        {
            if (playerTransform == null)
            {
                Notify("Player position is unavailable.");
                return;
            }
            RequestBackup(playerTransform.position);
        }

        public void OrderAllUnitsToFollow()
        {
            foreach (BackupUnitAI unit in units)
                if (unit != null) unit.FollowPlayer();
            Notify("Follow-player order sent.");
        }

        public void OrderAllUnitsToHold()
        {
            foreach (BackupUnitAI unit in units)
                if (unit != null) unit.HoldPosition();
            Notify("Hold-position order sent.");
        }

        public void StandDownAllUnits()
        {
            if (returnPoint == null)
            {
                Notify("Set a return point before standing units down.");
                return;
            }
            foreach (BackupUnitAI unit in units)
                if (unit != null) unit.StandDown(returnPoint.position);
            Notify("Stand-down order sent.");
        }

        private void Notify(string message)
        {
            BackupMessage?.Invoke(message);
            Debug.Log("[METRO POLICE] " + message, this);
        }
    }
}