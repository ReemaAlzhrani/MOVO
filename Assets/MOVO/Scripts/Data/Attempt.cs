using System;

namespace Movo.Data
{
    public class Attempt
    {
        public string AttemptId { get; set; }
        public string TaskId { get; set; }
        public int AttemptNumber { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public bool Completed { get; set; }
        public float? CompletionTimeSec { get; set; }
        public float? Accuracy { get; set; }
        public bool MovementCorrect { get; set; }
        public bool Successful { get; set; }

        // Reserved for later sprints (fixed defaults in Sprint 1)
        public bool Hinted { get; set; } = false;
        public bool Overridden { get; set; } = false;
    }
}