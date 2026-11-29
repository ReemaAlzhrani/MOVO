using UnityEngine;

namespace Movo.Data
{
    // Uploads every pending session: validate -> upload -> move to synced
    public class SessionSyncService
    {
        private readonly LocalSessionStore store;
        private readonly FirestoreUploader uploader;
        private bool isSyncing;

        public SessionSyncService(LocalSessionStore store, FirestoreUploader uploader)
        {
            this.store = store;
            this.uploader = uploader;
        }

        // Returns how many sessions were uploaded
        public async Awaitable<int> SyncPendingAsync()
        {
            if (isSyncing) return 0; // a sync is already running
            isSyncing = true;
            int uploaded = 0;

            try
            {
                foreach (Session session in store.LoadPending())
                {
                    var errors = SessionValidator.Validate(session);
                    if (errors.Count > 0)
                    {
                        Debug.LogError($"[MOVO] Session {session.SessionId} is invalid and was not uploaded:\n - " +
                                       string.Join("\n - ", errors));
                        store.MarkInvalid(session.SessionId);
                        continue;
                    }

                    if (await uploader.UploadAsync(session))
                    {
                        store.MarkSynced(session.SessionId);
                        uploaded++;
                    }
                    else
                    {
                        break; // most likely offline: keep the rest pending and retry later
                    }
                }
            }
            finally
            {
                isSyncing = false;
            }

            return uploaded;
        }
    }
}