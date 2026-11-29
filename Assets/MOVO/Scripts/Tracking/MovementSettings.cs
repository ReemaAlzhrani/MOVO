namespace Movo.Tracking
{
    public class MovementSettings
    {
        // wrong-movement bursts shorter than this are tracking noise
        public float NoiseToleranceSec { get; set; } = 0.15f;

        // PLACEHOLDER: tune after the headset session (B3) 
        public float MovementCorrectThreshold { get; set; } = 0.7f;
    }
}