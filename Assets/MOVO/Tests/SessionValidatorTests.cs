using Movo.Data;
using NUnit.Framework;

namespace Movo.Tests
{
    public class SessionValidatorTests
    {
        [Test]
        public void ValidSession_HasNoErrors()
        {
            Assert.IsEmpty(SessionValidator.Validate(TestData.EndedSession()));
        }

        [Test]
        public void SessionNotEnded_IsRejected()
        {
            Session s = TestData.EndedSession();
            s.Status = SessionStatus.Active;
            Assert.IsNotEmpty(SessionValidator.Validate(s));
        }

        [Test]
        public void TaskEndingBeforeItStarts_IsRejected()
        {
            Session s = TestData.EndedSession();
            s.Tasks[0].EndTime = s.Tasks[0].StartTime.AddSeconds(-1);
            Assert.IsNotEmpty(SessionValidator.Validate(s));
        }

        [Test]
        public void AttemptStartingBeforeItsTask_IsRejected()
        {
            Session s = TestData.EndedSession();
            s.Tasks[0].Attempts[0].StartTime = TestData.T0; // task starts at T0 + 2
            Assert.IsNotEmpty(SessionValidator.Validate(s));
        }

        [Test]
        public void SuccessfulWithWrongMovement_IsRejected()
        {
            Session s = TestData.EndedSession();
            s.Tasks[0].Attempts[0].MovementCorrect = false; // successful is still true
            Assert.IsNotEmpty(SessionValidator.Validate(s));
        }

        [Test]
        public void CompletionTimeWithoutCompletion_IsRejected()
        {
            Session s = TestData.EndedSession();
            s.Tasks[0].Attempts[1].CompletionTimeSec = 5f; // attempt 2 was not completed
            Assert.IsNotEmpty(SessionValidator.Validate(s));
        }

        [Test]
        public void AccuracyAboveOne_IsRejected()
        {
            Session s = TestData.EndedSession();
            s.Tasks[0].Attempts[0].Accuracy = 1.2f;
            Assert.IsNotEmpty(SessionValidator.Validate(s));
        }
    }
}