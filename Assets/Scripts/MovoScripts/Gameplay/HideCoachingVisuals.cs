using UnityEngine;

namespace Movo.Gameplay
{
    // The MR template's Coaching UI (welcome tutorial) must stay ACTIVE, because turning it off
    // also turns off passthrough. This hides what it shows (canvases and renderers) instead.
    public class HideCoachingVisuals : MonoBehaviour
    {
        [SerializeField] private GameObject coachingRoot;
        [SerializeField] private float refreshSec = 0.5f;

        private Canvas[] canvases = new Canvas[0];
        private Renderer[] renderers = new Renderer[0];
        private float nextRefresh;

        private void LateUpdate()
        {
            if (coachingRoot == null) return;

            // The tutorial activates new cards as it advances, so refresh the lists now and then
            if (Time.time >= nextRefresh)
            {
                canvases = coachingRoot.GetComponentsInChildren<Canvas>(true);
                renderers = coachingRoot.GetComponentsInChildren<Renderer>(true);
                nextRefresh = Time.time + refreshSec;
            }

            foreach (var c in canvases) if (c != null && c.enabled) c.enabled = false;
            foreach (var r in renderers) if (r != null && r.enabled) r.enabled = false;
        }
    }
}
