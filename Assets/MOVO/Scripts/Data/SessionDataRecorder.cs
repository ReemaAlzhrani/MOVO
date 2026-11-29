using System;

namespace Movo.Data
{
    public class SessionDataRecorder
    {
        private readonly LocalSessionStore store;

        public Session CurrentSession { get; private set; }

        public SessionDataRecorder(LocalSessionStore store)
        {
            this.store = store;
        }

        // Begin recording a session created by the game controller
        public void StartSession(Session session)
        {
            CurrentSession = session ?? throw new ArgumentNullException(nameof(session));
            store.Save(CurrentSession);
        }

        // storeLocally: add the attempt to its task and save immediately
        public void StoreLocally(Attempt attempt)
        {
            RequireSession();
            ExerciseTask task = CurrentSession.Tasks.Find(t => t.TaskId == attempt.TaskId)
                ?? throw new InvalidOperationException($"Task {attempt.TaskId} is not in the current session.");

            attempt.AttemptId = Guid.NewGuid().ToString();   // created when the attempt ends (contract)
            attempt.AttemptNumber = task.Attempts.Count + 1;
            task.Attempts.Add(attempt);
            store.Save(CurrentSession);
        }

        // storeTaskResult: close the task and save its result
        public void StoreTaskResult(ExerciseTask task)
        {
            RequireSession();
            int count = task.Attempts.Count;
            task.EndTime = count > 0 ? task.Attempts[count - 1].EndTime : DateTime.UtcNow;
            store.Save(CurrentSession);
        }

        // syncToCloud: save the final state locally, then upload (upload added in B6)
        public void SyncToCloud(Session session)
        {
            store.Save(session);
            // B6: upload, then store.MarkSynced(session.SessionId)
        }

        private void RequireSession()
        {
            if (CurrentSession == null)
                throw new InvalidOperationException("No active session. Call StartSession first.");
        }
    }
}