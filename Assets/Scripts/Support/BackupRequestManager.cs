using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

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
            bool spawnedThisRequest = false;
            BackupUnitAI unit = units.Find(candidate =>
                candidate != null && candidate.State == BackupUnitState.Available);

            if (unit == null)
            {
                if (units.Count >= maximumUnits)
                {
                    Notify("All backup units are currently assigned.");
                    return null;
                }

                Transform spawn = GetNextValidSpawnPoint();
                if (spawn == null)
                {
                    Notify("No valid backup spawn point is available on the NavMesh.");
                    return null;
                }
                if (!NavMesh.SamplePosition(spawn.position, out NavMeshHit spawnHit, 5f, NavMesh.AllAreas))
                {
                    Notify("Backup spawn point is not near a valid NavMesh.");
                    return null;
                }
                unit = Instantiate(backupPrefab, spawnHit.position, spawn.rotation);
                units.Add(unit);
                spawnedThisRequest = true;
            }

            if (!unit.RespondTo(scenePosition, playerTransform))
            {
                if (spawnedThisRequest)
                {
                    units.Remove(unit);
                    if (unit != null) Destroy(unit.gameObject);
                }
                Notify("Backup unit could not acquire a valid NavMesh route.");
                return null;
            }
            UnitDispatched?.Invoke(unit);
            Notify("Backup unit dispatched.");
            return unit;
        }

        private Transform GetNextValidSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0) return null;
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform candidate = spawnPoints[spawnIndex % spawnPoints.Length];
                spawnIndex++;
                if (candidate != null) return candidate;
            }
            return null;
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