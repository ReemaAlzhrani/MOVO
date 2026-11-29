using System;
using System.Collections;
using Movo.Data;
using Movo.Movement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Movo.Gameplay
{
    // One task = one play of one level. Spawns objects one by one; each object = one attempt (FR-16).
    // Generic for every exercise: the movement check comes from the assigned IMovementVerifier.
    public class BringToTargetTask : MonoBehaviour
    {
        [Header("Level 1 (trial values, Sprint 1)")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private int objectCount = 3;
        [Tooltip("Temporary: ends the attempt if the object is never grabbed (no time limit until Sprint 3).")]
        [SerializeField] private float grabTimeoutSec = 30f;
        [Tooltip("movementCorrect = accuracy >= this value.")]
        [SerializeField, Range(0f, 1f)] private float movementCorrectThreshold = 0.7f;
        [Tooltip("Wait after release so the object can fall/settle before checking the target.")]
        [SerializeField] private float settleDelaySec = 1f;

        [Header("Scene")]
        [SerializeField] private XRGrabInteractable objectPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private BasketTarget target;
        [SerializeField] private MonoBehaviour verifierBehaviour;   // must implement IMovementVerifier
        [SerializeField] private SessionRecorder recorder;

        private IMovementVerifier _verifier;
        private TaskRecord _task;

        private void Awake()
        {
            _verifier = verifierBehaviour as IMovementVerifier;
            if (_verifier == null) Debug.LogError("[MOVO] verifierBehaviour must implement IMovementVerifier.", this);
        }

        public IEnumerator Run()
        {
            _task = recorder.BeginTask(levelNumber);
            for (int i = 1; i <= objectCount; i++)
                yield return RunAttempt(i);
        }

        private IEnumerator RunAttempt(int attemptNumber)
        {
            XRGrabInteractable obj = Instantiate(objectPrefab, spawnPoint.position, spawnPoint.rotation);
            Rigidbody rb = obj.GetComponent<Rigidbody>();

            DateTime start = DateTime.UtcNow;   // object becomes available
            DateTime end;
            float validTime = 0f, correctTime = 0f;

            // 1) Wait for pick-up (or timeout)
            float waited = 0f;
            while (!obj.isSelected && waited < grabTimeoutSec)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (!obj.isSelected)
            {
                end = DateTime.UtcNow;
                Destroy(obj.gameObject);
                Record(attemptNumber, start, end, completed: false, accuracy: null);
                yield break;
            }

            // 2) Carry: pick-up -> release. Accuracy is weighted by time, not by frame count.
            while (obj.isSelected)
            {
                if (_verifier.IsTrackingValid)
                {
                    validTime += Time.deltaTime;
                    if (_verifier.IsMovementCorrect) correctTime += Time.deltaTime;
                }
                yield return null;
            }
            end = DateTime.UtcNow;   // released, at the target or anywhere else

            // 3) Let it settle, then check the target
            yield return new WaitForSeconds(settleDelaySec);
            bool completed = target.Contains(rb);

            double? accuracy = validTime > 0f ? Math.Round(correctTime / validTime, 3) : (double?)null;
            Record(attemptNumber, start, end, completed, accuracy);

            // Each object is attempted once: keep it in the basket but not grabbable, remove it otherwise.
            if (completed)
            {
                obj.enabled = false;
            }
            else
            {
                Destroy(obj.gameObject);
            }
        }

        private void Record(int attemptNumber, DateTime start, DateTime end, bool completed, double? accuracy)
        {
            bool movementCorrect = accuracy.HasValue && accuracy.Value >= movementCorrectThreshold;

            var attempt = new AttemptRecord
            {
                attemptId = Guid.NewGuid().ToString(),
                taskId = _task.taskId,
                attemptNumber = attemptNumber,
                startTime = Iso.Format(start),
                endTime = Iso.Format(end),
                completed = completed,
                completionTimeSec = completed ? Math.Round((end - start).TotalSeconds, 2) : (double?)null,
                accuracy = accuracy,
                movementCorrect = movementCorrect,
                successful = completed && movementCorrect   // FR-15, computed on the headset
            };

            recorder.AddAttempt(_task, attempt);
            Debug.Log($"[MOVO] Attempt {attemptNumber}: completed={completed} accuracy={accuracy?.ToString() ?? "null"} successful={attempt.successful}");
        }
    }
}
