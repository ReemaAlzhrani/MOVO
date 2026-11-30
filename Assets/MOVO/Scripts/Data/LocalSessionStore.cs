using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Movo.Data
{
    public class LocalSessionStore
    {
        private readonly string pendingDir;
        private readonly string syncedDir;
        private readonly string invalidDir;

        // Default: the app's persistent folder on the headset
        public LocalSessionStore()
            : this(Path.Combine(Application.persistentDataPath, "sessions")) { }

        // Custom folder: used by unit tests (B5)
        public LocalSessionStore(string rootDir)
        {
            pendingDir = Path.Combine(rootDir, "pending");
            syncedDir = Path.Combine(rootDir, "synced");
            Directory.CreateDirectory(pendingDir);
            Directory.CreateDirectory(syncedDir);

            invalidDir = Path.Combine(rootDir, "invalid");
            Directory.CreateDirectory(invalidDir);
        }

        // storeLocally: safe write (temp file, then replace)
        public void Save(Session session)
        {
            string path = Path.Combine(pendingDir, session.SessionId + ".json");
            string tempPath = path + ".tmp";

            string json = JsonConvert.SerializeObject(session, ContractJson.Settings);
            File.WriteAllText(tempPath, json);

            if (File.Exists(path))
                File.Replace(tempPath, path, null);
            else
                File.Move(tempPath, path);
        }

        // Ended sessions waiting for upload
        public List<Session> LoadPending() =>
            LoadAll().FindAll(s => s.Status == SessionStatus.Ended);

        // Sessions left unfinished by a previous run (app closed or headset off mid-session)
        public List<Session> LoadUnfinished() =>
            LoadAll().FindAll(s => s.Status != SessionStatus.Ended);

        private List<Session> LoadAll()
        {
            var sessions = new List<Session>();
            foreach (string file in Directory.GetFiles(pendingDir, "*.json"))
            {
                try
                {
                    Session session = JsonConvert.DeserializeObject<Session>(File.ReadAllText(file), ContractJson.Settings);
                    if (session != null) sessions.Add(session);
                }
                catch (JsonException e)
                {
                    // A damaged file must not block every other session: move it aside for review
                    Debug.LogError($"[MOVO] Could not read {Path.GetFileName(file)}, moved to invalid: {e.Message}");
                    string target = Path.Combine(invalidDir, Path.GetFileName(file));
                    if (File.Exists(target)) File.Delete(target);
                    File.Move(file, target);
                }
            }
            return sessions;
        }

        // Called after a successful upload
        public void MarkSynced(string sessionId) => MoveFromPending(sessionId, syncedDir);

        // Called when a session fails validation: kept for review, never uploaded
        public void MarkInvalid(string sessionId) => MoveFromPending(sessionId, invalidDir);

        private void MoveFromPending(string sessionId, string targetDir)
        {
            string from = Path.Combine(pendingDir, sessionId + ".json");
            string to = Path.Combine(targetDir, sessionId + ".json");
            if (File.Exists(to)) File.Delete(to);
            File.Move(from, to);
        }
    }
}