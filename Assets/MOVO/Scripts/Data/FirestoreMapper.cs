using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Movo.Data
{
    // Converts a session into one Firestore "commit" request body:
    // sessions/{sessionId}, tasks/{taskId}, attempts/{attemptId}
    public static class FirestoreMapper
    {
        private const int MaxWritesPerCommit = 500; // Firestore limit

        // Contract fields that become Firestore Timestamps
        private static readonly HashSet<string> TimestampFields = new HashSet<string> { "startTime", "endTime" };

        public static string BuildCommitBody(Session session, string projectId)
        {
            string root = $"projects/{projectId}/databases/(default)/documents";
            var writes = new JArray();

            writes.Add(BuildWrite($"{root}/sessions/{session.SessionId}", ToContractJson(session), "tasks"));

            foreach (ExerciseTask task in session.Tasks)
            {
                writes.Add(BuildWrite($"{root}/tasks/{task.TaskId}", ToContractJson(task), "attempts"));

                foreach (Attempt attempt in task.Attempts)
                    writes.Add(BuildWrite($"{root}/attempts/{attempt.AttemptId}", ToContractJson(attempt), null));
            }

            if (writes.Count > MaxWritesPerCommit)
                throw new InvalidOperationException($"Session has {writes.Count} documents; Firestore allows {MaxWritesPerCommit} per commit.");

            return new JObject { ["writes"] = writes }.ToString(Formatting.None);
        }

        // Same JSON as the data contract; dates stay as text, decimals as double
        private static JObject ToContractJson(object entity)
        {
            string json = JsonConvert.SerializeObject(entity, ContractJson.Settings);
            using var reader = new JsonTextReader(new StringReader(json))
            {
                DateParseHandling = DateParseHandling.None,
                FloatParseHandling = FloatParseHandling.Double
            };
            return JObject.Load(reader);
        }

        // One write = replace the whole document (creates it if missing -> upsert)
        private static JObject BuildWrite(string documentName, JObject data, string childListToRemove)
        {
            if (childListToRemove != null) data.Remove(childListToRemove);

            var fields = new JObject();
            foreach (JProperty property in data.Properties())
                fields[property.Name] = ToFirestoreValue(property.Name, property.Value);

            return new JObject
            {
                ["update"] = new JObject
                {
                    ["name"] = documentName,
                    ["fields"] = fields
                }
            };
        }

        private static JObject ToFirestoreValue(string fieldName, JToken value)
        {
            switch (value.Type)
            {
                case JTokenType.Null:
                    return new JObject { ["nullValue"] = null };
                case JTokenType.Boolean:
                    return new JObject { ["booleanValue"] = value };
                case JTokenType.Integer:
                    return new JObject { ["integerValue"] = value.ToString() }; // Firestore wants int64 as text
                case JTokenType.Float:
                    return new JObject { ["doubleValue"] = value };
                case JTokenType.String:
                    return TimestampFields.Contains(fieldName)
                        ? new JObject { ["timestampValue"] = value }
                        : new JObject { ["stringValue"] = value };
                default:
                    throw new NotSupportedException($"Field '{fieldName}' has unsupported type {value.Type}.");
            }
        }
    }
}