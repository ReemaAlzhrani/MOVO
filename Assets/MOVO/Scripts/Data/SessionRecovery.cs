using System;
using UnityEngine;

namespace Movo.Data
{
    // Closes sessions left ACTIVE by a previous run so their stored attempts are not lost.
    // Must run at startup, BEFORE a new session starts.
    public static class SessionRecovery
    {
        // Returns how many sessions were closed and queued for upload
        public static int RecoverUnfinished(LocalSessionStore store)
        {
            int recovered = 0;

            foreach (Session session in store.LoadUnfinished())
            {
                bool hasAttempts = session.Tasks.Exists(t => t.Attempts.Count > 0);
                if (!hasAttempts)
                {
                    Debug.LogWarning($"[MOVO] Unfinished session {session.SessionId} has no attempts; moved to invalid.");
                    store.MarkInvalid(session.SessionId);
                    continue;
                }

                Close(session);
                store.Save(session);
                recovered++;
                Debug.Log($"[MOVO] Recovered unfinished session {session.SessionId}.");
            }

            return recovered;
        }

        // Ends each task at its last attempt and the session at its last task
        public static void Close(Session session)
        {
            DateTime lastEnd = session.StartTime;

            foreach (ExerciseTask task in session.Tasks)
            {
                int count = task.Attempts.Count;
                task.EndTime = count > 0 ? task.Attempts[count - 1].EndTime : task.StartTime;
                if (task.EndTime > lastEnd) lastEnd = task.EndTime;
            }

            session.End(lastEnd);
        }
    }
}