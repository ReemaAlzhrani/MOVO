using System;
using System.Collections.Generic;

namespace Movo.Data
{
    public class Session
    {
        public string SessionId { get; set; }
        public string ContractVersion { get; set; } = "0.1";
        public string ChildId { get; set; }
        public string ExerciseId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public SessionStatus Status { get; set; } = SessionStatus.NotStarted;

        public List<ExerciseTask> Tasks { get; set; } = new List<ExerciseTask>();
    }
}