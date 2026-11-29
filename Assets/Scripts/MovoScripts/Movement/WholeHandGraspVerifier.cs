using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;

namespace Movo.Movement
{
    // Whole-hand grasp = index, middle, ring and little fingers all curled.
    // Uses XR Hands (Unity MR template):
    //  - XRHandTrackingEvents (Handedness = the trained hand) gives joint updates.
    //  - XRHandShape asset "WholeHandGrasp" holds the finger-curl conditions.
    public class WholeHandGraspVerifier : MonoBehaviour, IMovementVerifier
    {
        [Tooltip("XR Hand Tracking Events component for the trained hand.")]
        [SerializeField] private XRHandTrackingEvents handTrackingEvents;

        [Tooltip("Hand Shape asset: Index/Middle/Ring/Little -> Full Curl.")]
        [SerializeField] private XRHandShape wholeHandShape;

        private int _lastJointsFrame = -100;
        private bool _shapeMatched;

        private void OnEnable()
        {
            if (handTrackingEvents == null || wholeHandShape == null)
            {
                Debug.LogError("[MOVO] WholeHandGraspVerifier: assign handTrackingEvents and wholeHandShape.", this);
                return;
            }
            handTrackingEvents.jointsUpdated.AddListener(OnJointsUpdated);
            handTrackingEvents.trackingLost.AddListener(OnTrackingLost);
        }

        private void OnDisable()
        {
            if (handTrackingEvents == null) return;
            handTrackingEvents.jointsUpdated.RemoveListener(OnJointsUpdated);
            handTrackingEvents.trackingLost.RemoveListener(OnTrackingLost);
        }

        private void OnJointsUpdated(XRHandJointsUpdatedEventArgs args)
        {
            _lastJointsFrame = Time.frameCount;
            _shapeMatched = wholeHandShape.CheckConditions(args);
        }

        private void OnTrackingLost()
        {
            _lastJointsFrame = -100;
            _shapeMatched = false;
        }

        // Valid = joint data arrived this frame or the previous one (hand is being tracked).
        public bool IsTrackingValid => Time.frameCount - _lastJointsFrame <= 1;

        public bool IsMovementCorrect => IsTrackingValid && _shapeMatched;
    }
}
