using System.Text;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;

namespace Movo.Dev
{
    // Development only (B3): prints each finger's Full Curl to measure hand poses on the headset
    public class FingerCurlProbe : MonoBehaviour
    {
        [SerializeField] private XRHandTrackingEvents handTrackingEvents;
        [SerializeField] private float printIntervalSec = 0.5f;

        private float nextPrintTime;

        private static readonly XRHandFingerID[] Fingers =
        {
            XRHandFingerID.Thumb, XRHandFingerID.Index, XRHandFingerID.Middle,
            XRHandFingerID.Ring, XRHandFingerID.Little
        };

        private void OnEnable() => handTrackingEvents.jointsUpdated.AddListener(OnJointsUpdated);
        private void OnDisable() => handTrackingEvents.jointsUpdated.RemoveListener(OnJointsUpdated);

        private void OnJointsUpdated(XRHandJointsUpdatedEventArgs args)
        {
            if (Time.time < nextPrintTime) return;
            nextPrintTime = Time.time + printIntervalSec;

            var line = new StringBuilder("[MOVO curl]");
            foreach (XRHandFingerID finger in Fingers)
            {
                XRFingerShape shape = args.hand.CalculateFingerShape(finger, XRFingerShapeTypes.FullCurl);
                line.Append(shape.TryGetFullCurl(out float curl) ? $" {finger}={curl:0.00}" : $" {finger}=--");
            }
            Debug.Log(line.ToString());
        }
    }
}