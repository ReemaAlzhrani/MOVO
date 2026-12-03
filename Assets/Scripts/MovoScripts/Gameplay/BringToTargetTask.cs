using System;
using System.Collections;
using System.Collections.Generic;
using Movo.Data;
using Movo.Tracking;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Movo.Gameplay
{
    // One task = one play of one level. All objects are placed side by side at the start and the child
    // may pick ANY object that is not in the basket yet; each grab-and-release is one attempt (FR-16).
    // A dropped object can be picked up again (new attempt); if it falls off the table it goes back to its place.
    // The task ends when every object is in the basket, or after maxAttempts.
    // Attempt start = when the child can grab again (task start for the first attempt, then right after
    // the previous attempt ends), so completion time does not include time spent on earlier objects.
    // Generic for every exercise: the movement check comes from the assigned IMovementVerifier.
    public class BringToTargetTask : MonoBehaviour
    {
        [Header("Level 1 (trial values, Sprint 1)")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private int objectCount = 3;
        [Tooltip("Safety limit so a task always ends (e.g. if the child keeps dropping).")]
        [SerializeField] private int maxAttempts = 9;
        [Tooltip("Temporary: ends the attempt if nothing is grabbed (no time limit until Sprint 3).")]
        [SerializeField] private float grabTimeoutSec = 30f;
        [Tooltip("Wait after release so the object can fall/settle before checking the target.")]
        [SerializeField] private float settleDelaySec = 1f;

        [Header("Layout")]
        [Tooltip("Distance between objects in the row (metres). The row is centred on Spawn Point.")]
        [SerializeField] private float objectSpacing = 0.15f;

        [Header("Movement (trial values, tune on the headset)")]
        [SerializeField] private float noiseToleranceSec = 0.15f;
        [SerializeField, Range(0f, 1f)] private float movementCorrectThreshold = 0.7f;

        [Header("Scene")]
        [SerializeField] private XRGrabInteractable objectPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private BasketTarget target;
        [SerializeField] private MonoBehaviour verifierBehaviour;   // must implement IMovementVerifier

        private IMovementVerifier verifier;
        private MovementSettings settings;
        private InteractionLayerMask grabbableLayers;
        private readonly Dictionary<XRGrabInteractable, Vector3> homePositions = new Dictionary<XRGrabInteractable, Vector3>();

        private void Awake()
        {
            verifier = verifierBehaviour as IMovementVerifier;
            if (verifier == null) Debug.LogError("[MOVO] verifierBehaviour must implement IMovementVerifier.", this);

            settings = new MovementSettings
            {
                NoiseToleranceSec = noiseToleranceSec,
                MovementCorrectThreshold = movementCorrectThreshold
            };

            grabbableLayers = objectPrefab.interactionLayers;
        }

        // Plays one level as one task; every attempt is stored through the recorder
        public IEnumerator Run(Session session, SessionDataRecorder recorder)
        {
            var task = new ExerciseTask
            {
                TaskId = Guid.NewGuid().ToString(),
                SessionId = session.SessionId,
                LevelNumber = levelNumber,
                StartTime = DateTime.UtcNow
            };
            session.Tasks.Add(task);

            // Place every object in a row on the table
            var remaining = new List<XRGrabInteractable>();
            homePositions.Clear();
            Vector3 right = spawnPoint.right;
            float half = (objectCount - 1) / 2f;
            for (int i = 0; i < objectCount; i++)
            {
                Vector3 pos = spawnPoint.position + right * ((i - half) * objectSpacing);
                var obj = Instantiate(objectPrefab, pos, spawnPoint.rotation);
                homePositions[obj] = pos;
                remaining.Add(obj);
            }

            int attempts = 0;
            while (remaining.Count > 0 && attempts < maxAttempts)
            {
                yield return RunAttempt(remaining, task, recorder);
                attempts++;
            }
            foreach (var o in remaining) SetGrabbable(o, false);

            recorder.StoreTaskResult(task);
        }

        private IEnumerator RunAttempt(List<XRGrabInteractable> remaining, ExerciseTask task, SessionDataRecorder recorder)
        {
            foreach (var o in remaining) SetGrabbable(o, true);
            DateTime start = DateTime.UtcNow;   // the child can grab now
            var carryFrames = new List<MovementFrame>();

            // 1) Wait until the child grabs one of the remaining objects (or timeout)
            XRGrabInteractable obj = null;
            float waited = 0f;
            while (obj == null && waited < grabTimeoutSec)
            {
                obj = remaining.Find(o => o.isSelected);
                if (obj != null) break;
                waited += Time.deltaTime;
                yield return null;
            }

            // Only the grabbed object can be held during this attempt
            foreach (var o in remaining) if (o != obj) SetGrabbable(o, false);

            DateTime end;
            bool completed;
            Rigidbody rb = null;

            if (obj == null)
            {
                // Nothing grabbed before the timeout: a failed attempt with no carry, accuracy is null
                end = DateTime.UtcNow;
                completed = false;
            }
            else
            {
                rb = obj.GetComponent<Rigidbody>();

                // 2) Carry: record the verifier's result every frame (pick-up -> release)
                while (obj.isSelected)
                {
                    carryFrames.Add(new MovementFrame(verifier.CurrentFrameResult(), Time.deltaTime));
                    yield return null;
                }
                end = DateTime.UtcNow;   // released, at the target or anywhere else

                // 3) Let it settle, then check the target
                yield return new WaitForSeconds(settleDelaySec);
                completed = target.Contains(rb);
            }

            // 4) Build and store the attempt (B4 + B2)
            Attempt attempt = AttemptBuilder.Build(task.TaskId, start, end, completed, carryFrames, settings);
            recorder.StoreLocally(attempt);
            Debug.Log($"[MOVO] Attempt {attempt.AttemptNumber}: completed={attempt.Completed} " +
                      $"accuracy={attempt.Accuracy?.ToString("0.00") ?? "null"} successful={attempt.Successful}");

            if (obj == null) yield break;

            if (completed)
            {
                // In the basket: done, no longer grabbable (physics stays on, it rests in the basket)
                SetGrabbable(obj, false);
                remaining.Remove(obj);
            }
            else if (obj.transform.position.y < spawnPoint.position.y - 0.15f)
            {
                // Fell off the table: put it back in its place so the child can try again
                ReturnHome(obj, rb);
            }
            // Otherwise it stays where it landed on the table and can be picked up again
        }

        private void ReturnHome(XRGrabInteractable obj, Rigidbody rb)
        {
            if (!homePositions.TryGetValue(obj, out Vector3 home)) return;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = home;
            }
            obj.transform.SetPositionAndRotation(home, spawnPoint.rotation);
        }

        // Interaction layers instead of disabling the component, so the interactor never keeps
        // a stale reference to a disabled interactable.
        private void SetGrabbable(XRGrabInteractable obj, bool grabbable)
        {
            obj.interactionLayers = grabbable ? grabbableLayers : 0;
        }
    }
}
