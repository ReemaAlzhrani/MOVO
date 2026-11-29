using System;
using System.Collections.Generic;
using Movo.Data;

namespace Movo.Tracking
{
    // Builds the attempt record at the end of an attempt.
    // AttemptId and AttemptNumber are added later by SessionDataRecorder.StoreLocally.
    public static class AttemptBuilder
    {
        public static Attempt Build(
            string taskId,
            DateTime startTime,               // object became available
            DateTime endTime,                 // object released
            bool completed,                   // released inside the target (from A4)
            IReadOnlyList<MovementFrame> carryFrames,
            MovementSettings settings)
        {
            float? accuracy = MovementAccuracy.Calculate(carryFrames, settings.NoiseToleranceSec);
            bool movementCorrect = accuracy.HasValue && accuracy.Value >= settings.MovementCorrectThreshold;

            return new Attempt
            {
                TaskId = taskId,
                StartTime = startTime,
                EndTime = endTime,
                Completed = completed,
                CompletionTimeSec = completed ? (float)(endTime - startTime).TotalSeconds : (float?)null,
                Accuracy = accuracy,
                MovementCorrect = movementCorrect,
                Successful = completed && movementCorrect
            };
        }
    }
}