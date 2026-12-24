using System;

namespace ChainSawLeg.Game.Shared
{
    public interface IGameplayEventSubscriber
    {
        IDisposable Subscribe<TData>(
            string eventType,
            Action<GameplayEvent<TData>> handler);

        IDisposable Subscribe(
            string eventType,
            Action<IGameplayEvent> handler);
    }
}