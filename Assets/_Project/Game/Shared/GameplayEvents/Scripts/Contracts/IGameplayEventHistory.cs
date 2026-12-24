using System.Collections.Generic;

namespace ChainSawLeg.Shared
{
    public interface IGameplayEventHistory
    {
        GameplayEventHistoryCursor CaptureCursor();

        IReadOnlyList<GameplayEvent<TData>> GetEventsBefore<TData>(
            string eventType,
            GameplayEventHistoryCursor cursor);

        IReadOnlyList<GameplayEvent<TData>> GetEventsAfter<TData>(
            string eventType,
            GameplayEventHistoryCursor cursor);
    }
}