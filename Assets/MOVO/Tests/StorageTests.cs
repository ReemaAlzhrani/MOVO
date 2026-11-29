using System;
using System.IO;
using Movo.Data;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Movo.Tests
{
    public class StorageTests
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

        private string PendingDir => Path.Combine(root, "pending");

        // ---------- LocalSessionStore ----------

        [Test]
        public void Save_ThenLoadPending_ReturnsTheEndedSession()
        {
            store.Save(TestData.EndedSession());
            var pending = store.LoadPending();
            Assert.AreEqual(1, pending.Count);
            Assert.AreEqual("s-1", pending[0].SessionId);
        }

        [Test]
        public void LoadPending_IgnoresSessionsStillActive()
        {
            var active = new Session { SessionId = "s-active" };
            active.Start(TestData.T0);
            store.Save(active);
            Assert.AreEqual(0, store.LoadPending().Count);
        }

        [Test]
        public void SavingSameSessionTwice_KeepsOneFile_AndNoTempFiles()
        {
            Session session = TestData.EndedSession();
            store.Save(session);
            store.Save(session);
            Assert.AreEqual(1, Directory.GetFiles(PendingDir, "*.json").Length);
            Assert.AreEqual(0, Directory.GetFiles(PendingDir, "*.tmp").Length);
        }

        [Test]
        public void MarkSynced_MovesTheFileOutOfPending()
        {
            store.Save(TestData.EndedSession());
            store.MarkSynced("s-1");
            Assert.AreEqual(0, store.LoadPending().Count);
            Assert.IsTrue(File.Exists(Path.Combine(root, "synced", "s-1.json")));
        }

        // ---------- SessionDataRecorder ----------

        private (SessionDataRecorder recorder, Session session, ExerciseTask task) StartActiveSession()
        {
            var recorder = new SessionDataRecorder(store);
            var session = new Session { SessionId = "s-live", ChildId = "TEST-01", ExerciseId = "APPLE_PICKING" };
            session.Start(TestData.T0);
            recorder.StartSession(session);

            var task = new ExerciseTask { TaskId = "t-live", SessionId = "s-live", LevelNumber = 1, StartTime = TestData.T0 };
            session.Tasks.Add(task);
            return (recorder, session, task);
        }

        private static Attempt NewAttempt(string taskId, int startSec, int endSec) => new Attempt
        {
            TaskId = taskId,
            StartTime = TestData.T0.AddSeconds(startSec),
            EndTime = TestData.T0.AddSeconds(endSec)
        };

        [Test]
        public void StoreLocally_NumbersAttemptsInOrder_WithUniqueUuids()
        {
            var (recorder, _, task) = StartActiveSession();
            recorder.StoreLocally(NewAttempt(task.TaskId, 1, 5));
            recorder.StoreLocally(NewAttempt(task.TaskId, 6, 9));

            Assert.AreEqual(1, task.Attempts[0].AttemptNumber);
            Assert.AreEqual(2, task.Attempts[1].AttemptNumber);
            Assert.AreNotEqual(task.Attempts[0].AttemptId, task.Attempts[1].AttemptId);
            Assert.IsTrue(Guid.TryParse(task.Attempts[0].AttemptId, out _));
        }

        [Test]
        public void StoreLocally_WritesToDiskImmediately()
        {
            var (recorder, _, task) = StartActiveSession();
            recorder.StoreLocally(NewAttempt(task.TaskId, 1, 5));

            // Read the file directly, as if the headset had just turned off
            string json = File.ReadAllText(Path.Combine(PendingDir, "s-live.json"));
            Session onDisk = JsonConvert.DeserializeObject<Session>(json, ContractJson.Settings);
            Assert.AreEqual(1, onDisk.Tasks[0].Attempts.Count);
        }

        [Test]
        public void StoreLocally_BeforeStartSession_Throws()
        {
            var recorder = new SessionDataRecorder(store);
            Assert.Throws<InvalidOperationException>(() => recorder.StoreLocally(NewAttempt("t-x", 1, 2)));
        }

        [Test]
        public void StoreLocally_WithUnknownTask_Throws()
        {
            var (recorder, _, _) = StartActiveSession();
            Assert.Throws<InvalidOperationException>(() => recorder.StoreLocally(NewAttempt("no-such-task", 1, 2)));
        }

        [Test]
        public void StoreTaskResult_SetsTaskEndToLastAttemptEnd()
        {
            var (recorder, _, task) = StartActiveSession();
            recorder.StoreLocally(NewAttempt(task.TaskId, 1, 5));
            recorder.StoreLocally(NewAttempt(task.TaskId, 6, 9));
            recorder.StoreTaskResult(task);
            Assert.AreEqual(TestData.T0.AddSeconds(9), task.EndTime);
        }
    }
}