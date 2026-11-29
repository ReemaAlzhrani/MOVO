using System.Collections.Generic;

namespace Movo.Data
{
    public static class SessionValidator
    {
        public static List<string> Validate(Session session)
        {
            var errors = new List<string>();

            // Session
            if (string.IsNullOrEmpty(session.SessionId)) errors.Add("sessionId is missing.");
            if (session.Status != SessionStatus.Ended) errors.Add("status must be ENDED before upload.");
            if (session.EndTime < session.StartTime) errors.Add("session ends before it starts.");

            foreach (ExerciseTask task in session.Tasks)
            {
                string t = $"task {task.TaskId}";

                // Task
                if (string.IsNullOrEmpty(task.TaskId)) errors.Add("a task has no taskId.");
                if (task.SessionId != session.SessionId) errors.Add($"{t}: sessionId does not match its session.");
                if (task.EndTime < task.StartTime) errors.Add($"{t}: ends before it starts.");
                if (task.StartTime < session.StartTime || task.EndTime > session.EndTime)
                    errors.Add($"{t}: falls outside the session time.");

                foreach (Attempt a in task.Attempts)
                {
                    string p = $"attempt {a.AttemptNumber} of {t}";

                    // Attempt: links and times
                    if (string.IsNullOrEmpty(a.AttemptId)) errors.Add($"{p}: attemptId is missing.");
                    if (a.TaskId != task.TaskId) errors.Add($"{p}: taskId does not match its task.");
                    if (a.EndTime < a.StartTime) errors.Add($"{p}: ends before it starts.");
                    if (a.StartTime < task.StartTime || a.EndTime > task.EndTime)
                        errors.Add($"{p}: falls outside the task time.");

                    // Attempt: contract rules
                    if (a.Completed != a.CompletionTimeSec.HasValue)
                        errors.Add($"{p}: completionTimeSec must be set only when completed is true.");
                    if (a.Accuracy.HasValue && (a.Accuracy < 0f || a.Accuracy > 1f))
                        errors.Add($"{p}: accuracy must be between 0 and 1.");
                    if (a.Successful != (a.Completed && a.MovementCorrect))
                        errors.Add($"{p}: successful must equal completed AND movementCorrect.");
                }
            }

            return errors;
        }
    }
}