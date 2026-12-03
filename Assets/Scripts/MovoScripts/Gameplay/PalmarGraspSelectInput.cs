using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Movo.Gameplay
{
    // Lets the hand GRAB with a palmar (whole-hand) grasp, not only with a pinch.
    // It drives the hand interactor's Select input from XR Hands finger curl:
    //   grab    when the mean curl of index..little rises above grabCurl
    //   release when it falls below releaseCurl (hand opens)
    // A pinch can still grab, so a wrong movement can reach the basket and be recorded (contract case).
    // This only decides WHEN the object is held. Whether the movement is correct is still
    // decided by WholeHandGraspVerifier (WholeHandGrasp shape).
    public class PalmarGraspSelectInput : MonoBehaviour
    {
        [SerializeField] private XRHandTrackingEvents handTrackingEvents;
        [Tooltip("Near-Far Interactor of the same hand.")]
        [SerializeField] private XRBaseInputInteractor interactor;

        [Header("Palmar grasp (mean Full Curl of index, middle, ring, little)")]
        [SerializeField, Range(0f, 1f)] private float grabCurl = 0.30f;
        [SerializeField, Range(0f, 1f)] private float releaseCurl = 0.22f;

        [Header("Pinch can still grab (recorded as wrong movement)")]
        [SerializeField] private bool allowPinch = true;
        [SerializeField, Range(0f, 1f)] private float pinchGrab = 0.90f;
        [SerializeField, Range(0f, 1f)] private float pinchRelease = 0.60f;

        [Tooltip("Keep the grab through short tracking drop-outs (seconds).")]
        [SerializeField] private float trackingGraceSec = 0.3f;

        private static readonly XRHandFingerID[] Fingers =
        {
            XRHandFingerID.Index, XRHandFingerID.Middle, XRHandFingerID.Ring, XRHandFingerID.Little
        };

        private bool palmHeld, pinchHeld;
        private float lastJointsTime = -100f;

        private void OnEnable()
        {
            if (handTrackingEvents == null || interactor == null)
            {
                Debug.LogError("[MOVO] PalmarGraspSelectInput: assign handTrackingEvents and interactor.", this);
                enabled = false;
                return;
            }
            interactor.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            // Select as soon as the hand is closed near the object, even if it closed while approaching
            interactor.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.State;

            handTrackingEvents.jointsUpdated.AddListener(OnJointsUpdated);
            handTrackingEvents.trackingLost.AddListener(OnTrackingLost);
        }

        private void OnDisable()
        {
            if (handTrackingEvents != null)
            {
                handTrackingEvents.jointsUpdated.RemoveListener(OnJointsUpdated);
                handTrackingEvents.trackingLost.RemoveListener(OnTrackingLost);
            }
            if (interactor != null) interactor.selectInput.QueueManualState(false, 0f);
        }

        private void OnJointsUpdated(XRHandJointsUpdatedEventArgs args)
        {
            lastJointsTime = Time.time;

            float sum = 0f;
            int n = 0;
            foreach (XRHandFingerID finger in Fingers)
            {
                XRFingerShape shape = args.hand.CalculateFingerShape(finger, XRFingerShapeTypes.FullCurl);
                if (shape.TryGetFullCurl(out float curl)) { sum += curl; n++; }
            }
            if (n > 0)
            {
                float mean = sum / n;
                if (!palmHeld && mean >= grabCurl) palmHeld = true;
                else if (palmHeld && mean < releaseCurl) palmHeld = false;
            }

            if (allowPinch)
            {
                XRFingerShape pinch = args.hand.CalculateFingerShape(XRHandFingerID.Index, XRFingerShapeTypes.Pinch);
                if (pinch.TryGetPinch(out float p))
                {
                    if (!pinchHeld && p >= pinchGrab) pinchHeld = true;
                    else if (pinchHeld && p < pinchRelease) pinchHeld = false;
                }
            }
        }

        private void OnTrackingLost()
        {
            // Let the grace period decide; a long loss releases in Update
        }

        private void Update()
        {
            bool tracked = Time.time - lastJointsTime <= trackingGraceSec;
            if (!tracked) { palmHeld = false; pinchHeld = false; }

            bool pressed = tracked && (palmHeld || pinchHeld);
            interactor.selectInput.QueueManualState(pressed, pressed ? 1f : 0f);
        }
    }
}
