using Movo.Data;
using Movo.Tracking;
using NUnit.Framework;

namespace Movo.Tests
{
    public class MovementAccuracyTests
    {
        private const float Tolerance = 0.15f;
        private const float Delta = 1e-4f;

        private static MovementFrame C(float sec) => new MovementFrame(FrameResult.Correct, sec);
        private static MovementFrame I(float sec) => new MovementFrame(FrameResult.Incorrect, sec);
        private static MovementFrame X(float sec) => new MovementFrame(FrameResult.Invalid, sec);

        private static float? Acc(params MovementFrame[] frames) => MovementAccuracy.Calculate(frames, Tolerance);

        // ---------- MovementAccuracy ----------

        [Test]
        public void AllCorrect_IsOne()
        {
            Assert.AreEqual(1f, Acc(C(1f), C(1f)).Value, Delta);
        }

        [Test]
        public void HalfTheTimeWrong_IsHalf()
        {
            Assert.AreEqual(0.5f, Acc(C(1f), I(1f)).Value, Delta);
        }

        [Test]
        public void ShortWrongBurst_IsIgnoredAsNoise()
        {
            Assert.AreEqual(1f, Acc(C(1f), I(0.1f), C(1f)).Value, Delta);
        }

        [Test]
        public void LongWrongBurst_IsCounted()
        {
            // 0.2 s wrong out of 2.0 s
            Assert.AreEqual(0.9f, Acc(C(1f), I(0.2f), C(0.8f)).Value, Delta);
        }

        [Test]
        public void BurstExactlyAtTolerance_IsCounted()
        {
            // the rule is "shorter than 0.15 s", so 0.15 s counts as wrong
            Assert.Less(Acc(C(1f), I(0.15f), C(1f)).Value, 1f);
        }

        [Test]
        public void InvalidFrames_AreExcluded()
        {
            // 5 s of lost tracking does not count at all
            Assert.AreEqual(0.5f, Acc(C(1f), X(5f), I(1f)).Value, Delta);
        }

        [Test]
        public void LostTracking_DoesNotSplitAWrongBurst()
        {
            // 0.1 + 0.1 = 0.2 s wrong, even with lost tracking in between
            Assert.AreEqual(0.9f, Acc(C(1f), I(0.1f), X(0.5f), I(0.1f), C(0.8f)).Value, Delta);
        }

        [Test]
        public void NoValidFrames_IsNull()
        {
            Assert.IsNull(Acc());
            Assert.IsNull(Acc(X(1f), X(2f)));
        }

        // ---------- AttemptBuilder ----------

        private static readonly MovementSettings Settings = new MovementSettings();

        [Test]
        public void CompletedWithGoodMovement_IsSuccessful()
        {
            Attempt a = AttemptBuilder.Build("t-1", TestData.T0, TestData.T0.AddSeconds(8.4), true,
                new[] { C(3f) }, Settings);

            Assert.AreEqual(8.4f, a.CompletionTimeSec.Value, Delta);
            Assert.IsTrue(a.MovementCorrect);
            Assert.IsTrue(a.Successful);
        }

        [Test]
        public void NotCompleted_HasNoCompletionTime_AndIsNotSuccessful()
        {
            Attempt a = AttemptBuilder.Build("t-1", TestData.T0, TestData.T0.AddSeconds(5), false,
                new[] { C(3f) }, Settings);

            Assert.IsNull(a.CompletionTimeSec);
            Assert.IsTrue(a.MovementCorrect);
            Assert.IsFalse(a.Successful);
        }

        [Test]
        public void NoValidFrames_MovementIsNotCorrect()
        {
            Attempt a = AttemptBuilder.Build("t-1", TestData.T0, TestData.T0.AddSeconds(5), true,
                new[] { X(3f) }, Settings);

            Assert.IsNull(a.Accuracy);
            Assert.IsFalse(a.MovementCorrect);
            Assert.IsFalse(a.Successful);
        }
    }
}