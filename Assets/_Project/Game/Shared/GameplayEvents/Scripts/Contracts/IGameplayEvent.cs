using System;

namespace ChainSawLeg.Game.Shared
{
    public interface IGameplayEvent
    {
        string EventId { get; }
        string EventType { get; }
        DateTimeOffset Timestamp { get; }
        string SourceId { get; }
    }
}