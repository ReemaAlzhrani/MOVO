using System;
using Movo.Data;

namespace Movo.Tests
{
    internal static class TestData
    {
        public static readonly DateTime T0 = new DateTime(2026, 12, 1, 10, 15, 0, DateTimeKind.Utc);

        public static Session EndedSession(string sessionId = "s-1")
        {
            var session = new Session { SessionId = sessionId, ChildId = "TEST-01", ExerciseId = "APPLE_PICKING" };
            session.Start(T0);

            var task = new ExerciseTask { TaskId = "t-1", SessionId = sessionId, LevelNumber = 1, StartTime = T0.AddSeconds(2) };
            task.Attempts.Add(new Attempt
            {
                AttemptId = "a-1", TaskId = "t-1", AttemptNumber = 1,
                StartTime = T0.AddSeconds(2), EndTime = T0.AddSeconds(10),
                Completed = true, CompletionTimeSec = 8f, Accuracy = 0.9f,
                MovementCorrect = true, Successful = true
            });
            task.Attempts.Add(new Attempt
            {
                AttemptId = "a-2", TaskId = "t-1", AttemptNumber = 2,
                StartTime = T0.AddSeconds(11), EndTime = T0.AddSeconds(16),
                Completed = false, CompletionTimeSec = null, Accuracy = null,
                MovementCorrect = false, Successful = false
            });
            task.EndTime = T0.AddSeconds(16);
            session.Tasks.Add(task);

            session.End(T0.AddSeconds(20));
            return session;
        }
    }
}