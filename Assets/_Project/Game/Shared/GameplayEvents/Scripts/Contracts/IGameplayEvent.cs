namespace ChainSawLeg.Game.Shared
{
    public interface IGameplayEvent
    {
        string EventId { get; }
        string EventType { get; }
        System.DateTimeOffset Timestamp { get; }
        string SourceId { get; }

        object Data { get; }
    }
}