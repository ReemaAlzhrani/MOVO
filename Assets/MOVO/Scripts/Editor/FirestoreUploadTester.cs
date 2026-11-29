using Movo.Data;
using UnityEditor;
using UnityEngine;

namespace Movo.EditorTools
{
    public static class FirestoreUploadTester
    {
        [MenuItem("MOVO/Upload Pending Sessions")]
        private static async void UploadPending()
        {
            var store = new LocalSessionStore();
            var sync = new SessionSyncService(store, new FirestoreUploader(FirebaseConfig.Load()));

            Debug.Log("[MOVO] Uploading pending sessions...");
            int count = await sync.SyncPendingAsync();
            Debug.Log($"[MOVO] Uploaded {count} session(s).");
        }
    }
}