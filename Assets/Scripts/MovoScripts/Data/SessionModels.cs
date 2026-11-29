using System;
using System.Collections.Generic;

namespace Movo.Data
{
    // Shapes follow "MOVO Sprint 1 Data Contract" v0.1.
    // Field names = JSON keys (camelCase). Field order = JSON order.
    // Requires Newtonsoft (com.unity.nuget.newtonsoft-json) so nullable values serialize as null.

    public static class Iso
    {
        public static string Format(DateTime utc) =>
            utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");

        public static string Now() => Format(DateTime.UtcNow);
    }

    [Serializable]
    public class SessionRecord
    {
        public string sessionId;
        public string contractVersion = "0.1";
        public string childId;
        public string exerciseId;
        public string startTime;
        public string endTime;
        public string status;            // NOT_STARTED | ACTIVE | PAUSED | DISCONNECTED | ENDED
        public List<TaskRecord> tasks = new List<TaskRecord>();
    }

    [Serializable]
    public class TaskRecord
    {
        public string taskId;
        public string sessionId;
        public int levelNumber;
        public string startTime;
        public string endTime;

        // Reserved fields (filled in later sprints)
        public double? performanceScore = null;   // Sprint 2, FR-17
        public bool? mastered = null;             // Sprint 3, FR-18
        public bool levelLowered = false;         // Sprint 3, FR-22

        public List<AttemptRecord> attempts = new List<AttemptRecord>();
    }

    [Serializable]
    public class AttemptRecord
    {
        public string attemptId;
        public string taskId;
        public int attemptNumber;
        public string startTime;
        public string endTime;
        public bool completed;
        public double? completionTimeSec;
        public double? accuracy;
        public bool movementCorrect;
        public bool successful;

        // Reserved fields
        public bool hinted = false;               // Sprint 3, FR-13 / FR-15
        public bool overridden = false;           // FR-07
    }
}
