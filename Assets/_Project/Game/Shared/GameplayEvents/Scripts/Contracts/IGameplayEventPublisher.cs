namespace ChainSawLeg.Game.Shared
{
    public interface IGameplayEventPublisher
    {
        void Publish<TData>(
            string eventType,
            string sourceId,
            TData data);
    }
}