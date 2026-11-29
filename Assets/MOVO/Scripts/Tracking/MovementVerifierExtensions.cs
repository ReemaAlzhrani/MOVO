namespace Movo.Tracking
{
    public static class MovementVerifierExtensions
    {
        // Converts the verifier's state this frame into a FrameResult for accuracy (B4)
        public static FrameResult CurrentFrameResult(this IMovementVerifier verifier)
        {
            if (!verifier.IsTrackingValid) return FrameResult.Invalid;
            return verifier.IsMovementCorrect ? FrameResult.Correct : FrameResult.Incorrect;
        }
    }
}