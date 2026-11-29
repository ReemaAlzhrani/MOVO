using System.Runtime.Serialization;

namespace Movo.Data
{
    public enum SessionStatus
    {
        [EnumMember(Value = "NOT_STARTED")] NotStarted,
        [EnumMember(Value = "ACTIVE")] Active,
        [EnumMember(Value = "PAUSED")] Paused,
        [EnumMember(Value = "DISCONNECTED")] Disconnected,
        [EnumMember(Value = "ENDED")] Ended
    }
}