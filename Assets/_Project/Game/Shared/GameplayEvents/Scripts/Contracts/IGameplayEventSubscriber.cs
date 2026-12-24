using System;

namespace ChainSawLeg.Shared
{
    public interface IGameplayEventSubscriber
    {
        IDisposable Subscribe<TData>(
            string eventType,
            Action<GameplayEvent<TData>> handler);
    }
}