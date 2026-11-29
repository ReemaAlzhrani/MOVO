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

        // Sessions waiting for upload (only ended ones are uploaded)
        public List<Session> LoadPending()
        {
            var sessions = new List<Session>();
            foreach (string file in Directory.GetFiles(pendingDir, "*.json"))
            {
                string json = File.ReadAllText(file);
                Session session = JsonConvert.DeserializeObject<Session>(json, ContractJson.Settings);
                if (session != null && session.Status == SessionStatus.Ended)
                    sessions.Add(session);
            }
            return sessions;
        }

        // Called after a successful upload
        public void MarkSynced(string sessionId)
        {
            string from = Path.Combine(pendingDir, sessionId + ".json");
            string to = Path.Combine(syncedDir, sessionId + ".json");
            if (File.Exists(to)) File.Delete(to);
            File.Move(from, to);
        }
    }
}