namespace Movo.Tracking
{
    public enum FrameResult
    {
        Correct,    // the hand is in the intended movement
        Incorrect,  // the hand is tracked but in another movement
        Invalid     // hand tracking was lost: excluded from accuracy
    }

    // One frame during the carry, as judged by the movement verifier (B3)
    public readonly struct MovementFrame
    {
        public readonly FrameResult Result;
        public readonly float Duration; // seconds (Time.deltaTime)

        public MovementFrame(FrameResult result, float duration)
        {
            Result = result;
            Duration = duration;
        }
    }
}