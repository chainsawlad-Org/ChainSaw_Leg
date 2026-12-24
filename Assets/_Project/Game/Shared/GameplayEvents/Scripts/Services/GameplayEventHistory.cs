
using System;
using System.Collections.Generic;

namespace ChainSawLeg.Game.Shared
{
    public sealed class GameplayEventHistory : IGameplayEventHistory, IGameplayEventHistoryLifecycle
    {
        private readonly List<HistoryEntry> events =
            new List<HistoryEntry>();

        private Guid sessionId = Guid.NewGuid();

        private long currentPosition;

        public GameplayEventHistoryCursor CaptureCursor()
        {
            return new GameplayEventHistoryCursor(
                sessionId,
                currentPosition);
        }

        public IReadOnlyList<GameplayEvent<TData>> GetEventsBefore<TData>(
            string eventType,
            GameplayEventHistoryCursor cursor)
        {
            ValidateEventType(eventType);
            ValidateCursor(cursor);

            return GetEvents<TData>(
                eventType,
                cursor.Position,
                includeBoundary: true);
        }

        public IReadOnlyList<GameplayEvent<TData>> GetEventsAfter<TData>(
            string eventType,
            GameplayEventHistoryCursor cursor)
        {
            ValidateEventType(eventType);
            ValidateCursor(cursor);

            return GetEvents<TData>(
                eventType,
                cursor.Position,
                includeBoundary: false);
        }

        public IReadOnlyList<IGameplayEvent> GetEventsBefore(
            string eventType,
            GameplayEventHistoryCursor cursor)
        {
            ValidateEventType(eventType);
            ValidateCursor(cursor);

            return GetEvents(
                eventType,
                cursor.Position,
                includeBoundary: true);
        }

        public IReadOnlyList<IGameplayEvent> GetEventsAfter(
            string eventType,
            GameplayEventHistoryCursor cursor)
        {
            ValidateEventType(eventType);
            ValidateCursor(cursor);

            return GetEvents(
                eventType,
                cursor.Position,
                includeBoundary: false);
        }

        internal void Append(IGameplayEvent gameplayEvent)
        {
            if (gameplayEvent == null)
            {
                throw new ArgumentNullException(
                    nameof(gameplayEvent));
            }

            if (currentPosition == long.MaxValue)
            {
                throw new InvalidOperationException(
                    "Gameplay event history position limit reached.");
            }

            currentPosition++;

            events.Add(new HistoryEntry(
                currentPosition,
                gameplayEvent));
        }

        public void Clear()
        {
            events.Clear();

            currentPosition = 0;

            sessionId = Guid.NewGuid();
        }

        private IReadOnlyList<GameplayEvent<TData>> GetEvents<TData>(
            string eventType,
            long cursorPosition,
            bool includeBoundary)
        {
            List<GameplayEvent<TData>> result =
                new List<GameplayEvent<TData>>();

            foreach (HistoryEntry entry in events)
            {
                bool matchesPosition = includeBoundary
                    ? entry.Position <= cursorPosition
                    : entry.Position > cursorPosition;

                if (!matchesPosition)
                    continue;

                if (entry.GameplayEvent.EventType != eventType)
                    continue;

                if (!(entry.GameplayEvent is GameplayEvent<TData> typedEvent))
                {
                    throw new InvalidOperationException(
                        $"Event type '{eventType}' was requested " +
                        $"with an incompatible data type '{typeof(TData).Name}'.");
                }

                result.Add(typedEvent);
            }

            return result.AsReadOnly();
        }

        private IReadOnlyList<IGameplayEvent> GetEvents(
            string eventType,
            long cursorPosition,
            bool includeBoundary)
        {
            List<IGameplayEvent> result =
                new List<IGameplayEvent>();

            foreach (HistoryEntry entry in events)
            {
                bool matchesPosition = includeBoundary
                    ? entry.Position <= cursorPosition
                    : entry.Position > cursorPosition;

                if (!matchesPosition)
                    continue;

                if (entry.GameplayEvent.EventType != eventType)
                    continue;

                result.Add(entry.GameplayEvent);
            }

            return result.AsReadOnly();
        }

        private void ValidateCursor(
            GameplayEventHistoryCursor cursor)
        {
            if (cursor.SessionId != sessionId)
            {
                throw new InvalidOperationException(
                    "History cursor belongs to another gameplay event session.");
            }

            if (cursor.Position < 0 ||
                cursor.Position > currentPosition)
            {
                throw new InvalidOperationException(
                    "History cursor contains an invalid position.");
            }
        }

        private static void ValidateEventType(string eventType)
        {
            if (string.IsNullOrWhiteSpace(eventType))
            {
                throw new ArgumentException(
                    "Event type cannot be null or empty.",
                    nameof(eventType));
            }
        }

        private readonly struct HistoryEntry
        {
            public long Position { get; }

            public IGameplayEvent GameplayEvent { get; }

            public HistoryEntry(
                long position,
                IGameplayEvent gameplayEvent)
            {
                Position = position;
                GameplayEvent = gameplayEvent;
            }
        }
    }
}
