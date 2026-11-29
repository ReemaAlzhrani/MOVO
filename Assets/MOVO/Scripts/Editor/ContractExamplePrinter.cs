using System;
using Movo.Data;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace Movo.EditorTools
{
    public static class ContractExamplePrinter
    {
        [MenuItem("MOVO/Print Contract Example")]
        private static void Print()
        {
            var t0 = new DateTime(2026, 12, 1, 10, 15, 0, DateTimeKind.Utc);
            const string sessionId = "6b1e2f40-8a51-4c2d-9e17-0f3a5c8d2b11";
            const string taskId = "a9d4c3b2-1e6f-4a7b-8c90-2d5e6f7a8b9c";

            var task = new ExerciseTask
            {
                TaskId = taskId, SessionId = sessionId, LevelNumber = 1,
                StartTime = t0.AddSeconds(20), EndTime = t0.AddSeconds(65)
            };

            // Attempt 1: success
            task.Attempts.Add(new Attempt
            {
                AttemptId = "0c7f9e21-3b4a-4d5e-9f60-7a8b9c0d1e2f", TaskId = taskId, AttemptNumber = 1,
                StartTime = t0.AddSeconds(20), EndTime = t0.AddSeconds(28.4),
                Completed = true, CompletionTimeSec = 8.4f, Accuracy = 0.92f,
                MovementCorrect = true, Successful = true
            });

            // Attempt 2: dropped outside the basket
            task.Attempts.Add(new Attempt
            {
                AttemptId = "1d8e0f32-4c5b-4e6f-a071-8b9c0d1e2f30", TaskId = taskId, AttemptNumber = 2,
                StartTime = t0.AddSeconds(30), EndTime = t0.AddSeconds(41),
                Completed = false, CompletionTimeSec = null, Accuracy = 0.64f,
                MovementCorrect = true, Successful = false
            });

            // Attempt 3: reached the basket with the wrong movement
            task.Attempts.Add(new Attempt
            {
                AttemptId = "2e9f1a43-5d6c-4f70-b182-9c0d1e2f3a41", TaskId = taskId, AttemptNumber = 3,
                StartTime = t0.AddSeconds(43), EndTime = t0.AddSeconds(65),
                Completed = true, CompletionTimeSec = 22.0f, Accuracy = 0.31f,
                MovementCorrect = false, Successful = false
            });

            var session = new Session
            {
                SessionId = sessionId, ChildId = "TEST-01", ExerciseId = "APPLE_PICKING",
                StartTime = t0, EndTime = t0.AddSeconds(130), Status = SessionStatus.Ended
            };
            session.Tasks.Add(task);

            Debug.Log(JsonConvert.SerializeObject(session, ContractJson.Settings));
        }
    }
}