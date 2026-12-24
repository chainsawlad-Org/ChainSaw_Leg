namespace ChainSawLeg.Game.Shared
{
    public sealed class GameplayEvent<TData> : IGameplayEvent
    {
        public string EventId { get; }
        public string EventType { get; }
        public System.DateTimeOffset Timestamp { get; }
        public string SourceId { get; }
        public TData Data { get; }

        object IGameplayEvent.Data => Data;

        internal GameplayEvent(
            string eventId,
            string eventType,
            System.DateTimeOffset timestamp,
            string sourceId,
            TData data)
        {
            EventId = eventId;
            EventType = eventType;
            Timestamp = timestamp;
            SourceId = sourceId;
            Data = data;
        }
    }
}