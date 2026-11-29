using System;
using System.IO;
using Movo.Data;
using Newtonsoft.Json;
using UnityEngine;

namespace Movo.Gameplay
{
    // Builds the Session -> Task -> Attempt payload, saves it locally after every attempt (storeLocally),
    // and hands it to syncToCloud when the session ends.
    public class SessionRecorder : MonoBehaviour
    {
        [SerializeField] private string childId = "TEST-01";          // test code only, no personal data (PDPL)
        [SerializeField] private string exerciseId = "APPLE_PICKING";

        private SessionRecord _session;

        public string FilePath =>
            Path.Combine(Application.persistentDataPath, "sessions", _session.sessionId + ".json");

        public void StartSession()
        {
            _session = new SessionRecord
            {
                sessionId = Guid.NewGuid().ToString(),
                childId = childId,
                exerciseId = exerciseId,
                startTime = Iso.Now(),
                status = "ACTIVE"
            };
            StoreLocally();
        }

        public TaskRecord BeginTask(int levelNumber)
        {
            var task = new TaskRecord
            {
                taskId = Guid.NewGuid().ToString(),
                sessionId = _session.sessionId,
                levelNumber = levelNumber,
                startTime = Iso.Now()   // first object becomes available right after this
            };
            _session.tasks.Add(task);
            return task;
        }

        public void AddAttempt(TaskRecord task, AttemptRecord attempt)
        {
            task.attempts.Add(attempt);
            task.endTime = attempt.endTime;   // task ends when its last attempt ends
            StoreLocally();
        }

        public void EndSession()
        {
            _session.endTime = Iso.Now();
            _session.status = "ENDED";
            StoreLocally();
            SyncToCloud();
        }

        private void StoreLocally()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(_session, Formatting.Indented));
        }

        private void SyncToCloud()
        {
            // TODO: upload to the cloud database once Toleen & Asma share the endpoint.
            // On failure keep the file locally with SyncStatus PENDING (headset-only) and retry later.
            Debug.Log($"[MOVO] Session saved, ready to upload: {FilePath}");
        }
    }
}
