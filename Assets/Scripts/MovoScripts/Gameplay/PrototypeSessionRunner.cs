using System.Collections;
using UnityEngine;

namespace Movo.Gameplay
{
    // Sprint 1 only: starts a session automatically, plays one task, ends the session.
    // Replaced later by the dashboard-driven start/pause/end flow (FR-05, FR-06).
    public class PrototypeSessionRunner : MonoBehaviour
    {
        [SerializeField] private SessionRecorder recorder;
        [SerializeField] private BringToTargetTask task;
        [SerializeField] private float startDelaySec = 3f;   // time to put the headset on

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(startDelaySec);
            recorder.StartSession();
            yield return task.Run();
            recorder.EndSession();
        }
    }
}
