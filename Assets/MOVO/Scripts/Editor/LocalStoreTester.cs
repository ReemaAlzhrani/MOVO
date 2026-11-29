using System;
using System.IO;
using Movo.Data;
using UnityEditor;
using UnityEngine;

namespace Movo.EditorTools
{
    public static class LocalStoreTester
    {
        [MenuItem("MOVO/Test Local Store")]
        private static void Run()
        {
            var store = new LocalSessionStore();
            var recorder = new SessionDataRecorder(store);
                        DateTime t0 = DateTime.UtcNow.AddSeconds(-30);

            var session = new Session
            {
                SessionId = Guid.NewGuid().ToString(),
                ChildId = "TEST-01",
                ExerciseId = "APPLE_PICKING"
            };
            session.Start(t0);
            recorder.StartSession(session);

            var task = new ExerciseTask
            {
                TaskId = Guid.NewGuid().ToString(),
                SessionId = session.SessionId,
                LevelNumber = 1,
                StartTime = t0.AddSeconds(2)
            };
            session.Tasks.Add(task);

            recorder.StoreLocally(new Attempt
            {
                TaskId = task.TaskId,
                StartTime = t0.AddSeconds(2), EndTime = t0.AddSeconds(10),
                Completed = true, CompletionTimeSec = 8f, Accuracy = 0.9f,
                MovementCorrect = true, Successful = true
            });
            recorder.StoreLocally(new Attempt
            {
                TaskId = task.TaskId,
                StartTime = t0.AddSeconds(11), EndTime = t0.AddSeconds(16),
                Completed = false, CompletionTimeSec = null, Accuracy = 0.5f,
                MovementCorrect = true, Successful = false
            });

            recorder.StoreTaskResult(task);
            session.End(t0.AddSeconds(20));
            recorder.SyncToCloud(session);

            var pending = store.LoadPending();
            Debug.Log($"Pending sessions: {pending.Count}");
            Debug.Log($"Last session attempts: {pending[pending.Count - 1].Tasks[0].Attempts.Count}");

            string folder = Path.Combine(Application.persistentDataPath, "sessions", "pending");
            Debug.Log($"Folder: {folder}");
            EditorUtility.RevealInFinder(folder);
        }
    }
}