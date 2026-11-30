using System;
using System.IO;
using Movo.Data;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Movo.Tests
{
    public class SessionRecoveryTests
    {
        private string root;
        private LocalSessionStore store;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "movo-tests-" + Guid.NewGuid());
            store = new LocalSessionStore(root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        // A session that stopped mid-task: two attempts stored, never ended
        private Session SaveInterruptedSession(bool withAttempts)
        {
            var recorder = new SessionDataRecorder(store);
            var session = new Session { SessionId = "s-cut", ChildId = "TEST-01", ExerciseId = "APPLE_PICKING" };
            session.Start(TestData.T0);
            recorder.StartSession(session);

            var task = new ExerciseTask { TaskId = "t-cut", SessionId = "s-cut", LevelNumber = 1, StartTime = TestData.T0.AddSeconds(2) };
            session.Tasks.Add(task);

            if (withAttempts)
            {
                recorder.StoreLocally(new Attempt { TaskId = "t-cut", StartTime = TestData.T0.AddSeconds(2), EndTime = TestData.T0.AddSeconds(10) });
                recorder.StoreLocally(new Attempt { TaskId = "t-cut", StartTime = TestData.T0.AddSeconds(11), EndTime = TestData.T0.AddSeconds(16) });
            }
            else
            {
                store.Save(session);
            }
            return session;
        }

        [Test]
        public void InterruptedSession_IsClosedAtItsLastAttempt_AndQueuedForUpload()
        {
            SaveInterruptedSession(withAttempts: true);

            Assert.AreEqual(1, SessionRecovery.RecoverUnfinished(store));

            var pending = store.LoadPending();
            Assert.AreEqual(1, pending.Count);
            Assert.AreEqual(SessionStatus.Ended, pending[0].Status);
            Assert.AreEqual(TestData.T0.AddSeconds(16), pending[0].EndTime);
            Assert.AreEqual(TestData.T0.AddSeconds(16), pending[0].Tasks[0].EndTime);
            Assert.IsEmpty(SessionValidator.Validate(pending[0]));
        }

        [Test]
        public void InterruptedSessionWithoutAttempts_IsMovedToInvalid()
        {
            SaveInterruptedSession(withAttempts: false);

            Assert.AreEqual(0, SessionRecovery.RecoverUnfinished(store));
            Assert.AreEqual(0, store.LoadPending().Count);
            Assert.IsTrue(File.Exists(Path.Combine(root, "invalid", "s-cut.json")));
        }

        [Test]
        public void EndedSessions_AreLeftUntouched()
        {
            store.Save(TestData.EndedSession());
            Assert.AreEqual(0, SessionRecovery.RecoverUnfinished(store));
            Assert.AreEqual(1, store.LoadPending().Count);
        }

        [Test]
        public void EmptyTaskAfterTheLastAttempt_StillGivesAValidSession()
        {
            Session session = SaveInterruptedSession(withAttempts: true);
            // A second task started after the last attempt, then the app closed
            session.Tasks.Add(new ExerciseTask { TaskId = "t-empty", SessionId = "s-cut", LevelNumber = 1, StartTime = TestData.T0.AddSeconds(20) });
            store.Save(session);

            SessionRecovery.RecoverUnfinished(store);

            Session closed = store.LoadPending()[0];
            Assert.AreEqual(TestData.T0.AddSeconds(20), closed.EndTime);
            Assert.IsEmpty(SessionValidator.Validate(closed));
        }

        [Test]
        public void DamagedFile_IsMovedToInvalid_AndDoesNotBlockOthers()
        {
            store.Save(TestData.EndedSession());
            File.WriteAllText(Path.Combine(root, "pending", "broken.json"), "{ not valid json");

            // The damaged file is expected to log an error
            LogAssert.Expect(LogType.Error, new Regex("Could not read broken.json"));

            Assert.AreEqual(1, store.LoadPending().Count);
            Assert.IsTrue(File.Exists(Path.Combine(root, "invalid", "broken.json")));
        }
    }
}