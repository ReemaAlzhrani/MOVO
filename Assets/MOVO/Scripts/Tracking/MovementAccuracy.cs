using System.Collections.Generic;

namespace Movo.Tracking
{
    public static class MovementAccuracy
    {
        // Share of valid carry time in which the movement was correct, or null if no valid frames
        public static float? Calculate(IReadOnlyList<MovementFrame> frames, float noiseToleranceSec)
        {
            float correctTime = 0f;
            float incorrectTime = 0f;
            float wrongBurst = 0f; // length of the current run of incorrect frames

            foreach (MovementFrame frame in frames)
            {
                if (frame.Result == FrameResult.Invalid)
                    continue; // excluded, and does not split a wrong burst

                if (frame.Result == FrameResult.Incorrect)
                {
                    wrongBurst += frame.Duration;
                    continue;
                }

                // A correct frame ends the current wrong burst
                CloseBurst(ref wrongBurst, ref correctTime, ref incorrectTime, noiseToleranceSec);
                correctTime += frame.Duration;
            }

            CloseBurst(ref wrongBurst, ref correctTime, ref incorrectTime, noiseToleranceSec);

            float validTime = correctTime + incorrectTime;
            if (validTime <= 0f) return null;
            return correctTime / validTime;
        }

        // Short bursts are noise and count as correct; longer ones count as incorrect
        private static void CloseBurst(ref float burst, ref float correctTime, ref float incorrectTime, float tolerance)
        {
            if (burst <= 0f) return;
            if (burst < tolerance) correctTime += burst;
            else incorrectTime += burst;
            burst = 0f;
        }
    }
}