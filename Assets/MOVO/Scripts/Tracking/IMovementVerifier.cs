namespace Movo.Tracking
{
    // One implementation per target movement (whole-hand grasp, pincer, wrist rotation, finger extension).
    // Read once per frame while the object is carried.
    public interface IMovementVerifier
    {
        // Hand is tracked with high confidence this frame. Invalid frames are excluded from accuracy.
        bool IsTrackingValid { get; }

        // The intended movement pattern is held this frame.
        bool IsMovementCorrect { get; }
    }
}
