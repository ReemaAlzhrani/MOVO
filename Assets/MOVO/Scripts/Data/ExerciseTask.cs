using System;
using System.Collections.Generic;

namespace Movo.Data
{
    public class ExerciseTask
    {
        public string TaskId { get; set; }
        public string SessionId { get; set; }
        public int LevelNumber { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        // Reserved for later sprints
        public float? PerformanceScore { get; set; } = null;
        public bool? Mastered { get; set; } = null;
        public bool LevelLowered { get; set; } = false;

        public List<Attempt> Attempts { get; set; } = new List<Attempt>();
    }
}