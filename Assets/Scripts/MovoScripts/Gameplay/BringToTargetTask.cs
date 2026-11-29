using System;
using System.Collections;
using System.Collections.Generic;
using Movo.Data;
using Movo.Tracking;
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
        [Tooltip("Wait after release so the object can fall/settle before checking the target.")]
        [SerializeField] private float settleDelaySec = 1f;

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

        private void Awake()
        {
            verifier = verifierBehaviour as IMovementVerifier;
            if (verifier == null) Debug.LogError("[MOVO] verifierBehaviour must implement IMovementVerifier.", this);

            settings = new MovementSettings
            {
                NoiseToleranceSec = noiseToleranceSec,
                MovementCorrectThreshold = movementCorrectThreshold
            };
        }

        // Plays one level as one task; every attempt is stored through the recorder
        public IEnumerator Run(Session session, SessionDataRecorder recorder)
        {
            var task = new ExerciseTask
            {
                TaskId = Guid.NewGuid().ToString(),
                SessionId = session.SessionId,
                LevelNumber = levelNumber,
                StartTime = DateTime.UtcNow   // first object becomes available right after this
            };
            session.Tasks.Add(task);

            for (int i = 0; i < objectCount; i++)
                yield return RunAttempt(task, recorder);

            recorder.StoreTaskResult(task);
        }

        private IEnumerator RunAttempt(ExerciseTask task, SessionDataRecorder recorder)
        {
            XRGrabInteractable obj = Instantiate(objectPrefab, spawnPoint.position, spawnPoint.rotation);
            Rigidbody rb = obj.GetComponent<Rigidbody>();

            DateTime start = DateTime.UtcNow;   // object becomes available
            var carryFrames = new List<MovementFrame>();

            // 1) Wait for pick-up (or timeout)
            float waited = 0f;
            while (!obj.isSelected && waited < grabTimeoutSec)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            DateTime end;
            bool completed;

            if (!obj.isSelected)
            {
                // Never grabbed: no carry frames, so accuracy is null
                end = DateTime.UtcNow;
                completed = false;
            }
            else
            {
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

            // Each object is attempted once: keep it in the basket but not grabbable, remove it otherwise.
            if (completed) obj.enabled = false;
            else Destroy(obj.gameObject);
        }
    }
}