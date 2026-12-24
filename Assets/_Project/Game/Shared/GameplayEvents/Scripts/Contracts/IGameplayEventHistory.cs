using System.Collections.Generic;

namespace ChainSawLeg.Game.Shared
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

        IReadOnlyList<IGameplayEvent> GetEventsBefore(
            string eventType,
            GameplayEventHistoryCursor cursor);

        IReadOnlyList<IGameplayEvent> GetEventsAfter(
            string eventType,
            GameplayEventHistoryCursor cursor);
    }
}