using System;
using System.Collections;
using Movo.Data;
using UnityEngine;

namespace Movo.Gameplay
{
    // Sprint 1 only: plays the GameSessionController role (start -> one task -> end -> upload).
    // Replaced later by the dashboard-driven start/pause/end flow (FR-05, FR-06).
    public class PrototypeSessionRunner : MonoBehaviour
    {
        [SerializeField] private BringToTargetTask task;
        [SerializeField] private float startDelaySec = 3f;   // time to put the headset on
        [SerializeField] private string childId = "TEST-01";          // test code only, no personal data (PDPL)
        [SerializeField] private string exerciseId = "APPLE_PICKING";

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(startDelaySec);

            var store = new LocalSessionStore();
            var sync = new SessionSyncService(store, new FirestoreUploader(FirebaseConfig.Load()));

            // 1) Close sessions left unfinished by a previous run (BEFORE the new session starts)
            SessionRecovery.RecoverUnfinished(store);

            // 2) Retry uploads left pending from earlier runs, in the background
            Upload(sync);

            var recorder = new SessionDataRecorder(store, sync);

            var session = new Session
            {
                SessionId = Guid.NewGuid().ToString(),
                ChildId = childId,
                ExerciseId = exerciseId
            };
            session.Start();
            recorder.StartSession(session);

            yield return task.Run(session, recorder);

            session.End();
            Upload(recorder, session);
        }

        // Coroutines cannot await, so the upload runs as a separate async method
        private async void Upload(SessionDataRecorder recorder, Session session)
        {
            await recorder.SyncToCloud(session);
            Debug.Log("[MOVO] Session ended; local save and upload finished.");
        }
        
        // Startup retry: uploads anything still pending from earlier sessions
        private async void Upload(SessionSyncService sync)
        {
            int count = await sync.SyncPendingAsync();
            if (count > 0) Debug.Log($"[MOVO] Uploaded {count} pending session(s) from earlier runs.");
        }
    }
}