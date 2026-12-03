using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;

namespace Movo.Gameplay
{
    // The MR template's GoalManager turns passthrough OFF at start and only turns it back ON when the
    // user goes through (or skips) the welcome tutorial. MOVO hides that tutorial, so this script asks
    // the template's own ARFeatureController to turn passthrough ON, and turns it on again if anything
    // switches it off later.
    // Uses reflection so it does not depend on the template's namespace.
    public class PassthroughOnStart : MonoBehaviour
    {
        private MonoBehaviour featureController;
        private MethodInfo toggleMethod;

        private IEnumerator Start()
        {
            // Let GoalManager.Start (which turns passthrough off) run first
            yield return null;
            yield return null;

            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mb.GetType().Name == "ARFeatureController") { featureController = mb; break; }

            if (featureController == null)
            {
                Debug.LogWarning("[MOVO] PassthroughOnStart: ARFeatureController not found.", this);
                yield break;
            }

            toggleMethod = featureController.GetType().GetMethod("TogglePassthrough", new[] { typeof(bool) });
            if (toggleMethod == null)
            {
                Debug.LogWarning("[MOVO] PassthroughOnStart: TogglePassthrough(bool) not found.", this);
                yield break;
            }

            var eventProp = featureController.GetType().GetProperty("onARPassthroughFeatureChanged");
            if (eventProp?.GetValue(featureController) is UnityEvent<bool> changed)
                changed.AddListener(OnPassthroughChanged);

            TurnOn();
        }

        private void OnPassthroughChanged(bool on)
        {
            if (!on && isActiveAndEnabled) StartCoroutine(TurnOnNextFrame());
        }

        private IEnumerator TurnOnNextFrame()
        {
            yield return null;
            TurnOn();
        }

        private void TurnOn()
        {
            toggleMethod.Invoke(featureController, new object[] { true });
            Debug.Log("[MOVO] Passthrough turned on");
        }
    }
}
