namespace ChainSawLeg.Shared
{
    public interface IGameplayEventPublisher
    {
        void Publish<TData>(GameplayEvent<TData> gameplayEvent);
    }
}