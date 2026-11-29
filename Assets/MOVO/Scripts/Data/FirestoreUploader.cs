using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Movo.Data
{
    public class FirestoreUploader
    {
        private readonly FirebaseConfig config;

        public FirestoreUploader(FirebaseConfig config)
        {
            this.config = config;
        }

        // Sends the whole session in one atomic commit. Returns true on success.
        public async Awaitable<bool> UploadAsync(Session session)
        {
            string url = $"https://firestore.googleapis.com/v1/projects/{config.ProjectId}" +
                         $"/databases/(default)/documents:commit?key={config.ApiKey}";
            string body = FirestoreMapper.BuildCommitBody(session, config.ProjectId);

            using var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15; // seconds

            await request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
                return true;

            Debug.LogWarning($"[MOVO] Upload failed for session {session.SessionId}: " +
                             $"{request.responseCode} {request.error}\n{request.downloadHandler.text}");
            return false;
        }
    }
}