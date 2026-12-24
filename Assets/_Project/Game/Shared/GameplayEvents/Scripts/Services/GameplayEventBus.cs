
using System;
using System.Collections.Generic;

namespace ChainSawLeg.Game.Shared
{
    public sealed class GameplayEventBus :
        IGameplayEventPublisher,
        IGameplayEventSubscriber
    {
        private readonly GameplayEventHistory history;
        private readonly IGameplayEventDiagnostics diagnostics;

        private readonly Dictionary<string, Type> eventDataTypes =
            new Dictionary<string, Type>();

        private readonly Dictionary<string, List<ISubscription>> subscriptions =
            new Dictionary<string, List<ISubscription>>();

        public GameplayEventBus(
            GameplayEventHistory history,
            IGameplayEventDiagnostics diagnostics)
        {
            this.history = history ??
                throw new ArgumentNullException(nameof(history));

            this.diagnostics = diagnostics ??
                throw new ArgumentNullException(nameof(diagnostics));
        }

        public void Publish<TData>(
            string eventType,
            string sourceId,
            TData data)
        {
            ValidateEventType(eventType);
            ValidateSourceId(sourceId);

            ValidateDataType<TData>(eventType);

            GameplayEvent<TData> gameplayEvent =
                new GameplayEvent<TData>(
                    Guid.NewGuid().ToString("N"),
                    eventType,
                    DateTimeOffset.UtcNow,
                    sourceId,
                    data);

            history.Append(gameplayEvent);

            if (!subscriptions.TryGetValue(
                    eventType,
                    out List<ISubscription> eventSubscriptions))
            {
                return;
            }

            ISubscription[] snapshot = eventSubscriptions.ToArray();

            foreach (ISubscription subscription in snapshot)
            {
                try
                {
                    subscription.Invoke(gameplayEvent);
                }
                catch (Exception exception)
                {
                    ReportHandlerException(
                        gameplayEvent,
                        exception);
                }
            }
        }

        public IDisposable Subscribe<TData>(
            string eventType,
            Action<GameplayEvent<TData>> handler)
        {
            ValidateEventType(eventType);

            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            ValidateDataType<TData>(eventType);

            TypedSubscription<TData> subscription =
                new TypedSubscription<TData>(
                    eventType,
                    handler,
                    RemoveSubscription);

            AddSubscription(eventType, subscription);

            return subscription;
        }

        public IDisposable Subscribe(
            string eventType,
            Action<IGameplayEvent> handler)
        {
            ValidateEventType(eventType);

            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            UntypedSubscription subscription =
                new UntypedSubscription(
                    eventType,
                    handler,
                    RemoveSubscription);

            AddSubscription(eventType, subscription);

            return subscription;
        }

        private void AddSubscription(
            string eventType,
            ISubscription subscription)
        {
            if (!subscriptions.TryGetValue(
                    eventType,
                    out List<ISubscription> eventSubscriptions))
            {
                eventSubscriptions = new List<ISubscription>();

                subscriptions.Add(
                    eventType,
                    eventSubscriptions);
            }

            eventSubscriptions.Add(subscription);
        }

        private void ValidateDataType<TData>(string eventType)
        {
            Type requestedType = typeof(TData);

            if (eventDataTypes.TryGetValue(
                    eventType,
                    out Type registeredType))
            {
                if (registeredType != requestedType)
                {
                    throw new InvalidOperationException(
                        $"Event type '{eventType}' is already registered " +
                        $"with data type '{registeredType.Name}', " +
                        $"but '{requestedType.Name}' was requested.");
                }

                return;
            }

            eventDataTypes.Add(
                eventType,
                requestedType);
        }

        private void RemoveSubscription(ISubscription subscription)
        {
            if (!subscriptions.TryGetValue(
                    subscription.EventType,
                    out List<ISubscription> eventSubscriptions))
            {
                return;
            }

            eventSubscriptions.Remove(subscription);

            if (eventSubscriptions.Count == 0)
            {
                subscriptions.Remove(subscription.EventType);
            }
        }

        private void ReportHandlerException(
            IGameplayEvent gameplayEvent,
            Exception exception)
        {
            try
            {
                diagnostics.ReportHandlerException(
                    gameplayEvent,
                    exception);
            }
            catch
            {
                // Diagnostic errors must not interrupt event delivery.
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

        private static void ValidateSourceId(string sourceId)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException(
                    "Source ID cannot be null or empty.",
                    nameof(sourceId));
            }
        }

        private interface ISubscription
        {
            string EventType { get; }

            void Invoke(IGameplayEvent gameplayEvent);
        }

        private sealed class TypedSubscription<TData> :
            ISubscription,
            IDisposable
        {
            private readonly Action<GameplayEvent<TData>> handler;
            private readonly Action<ISubscription> remove;

            private bool isDisposed;

            public string EventType { get; }

            public TypedSubscription(
                string eventType,
                Action<GameplayEvent<TData>> handler,
                Action<ISubscription> remove)
            {
                EventType = eventType;
                this.handler = handler;
                this.remove = remove;
            }

            public void Invoke(IGameplayEvent gameplayEvent)
            {
                handler((GameplayEvent<TData>)gameplayEvent);
            }

            public void Dispose()
            {
                if (isDisposed)
                    return;

                isDisposed = true;
                remove(this);
            }
        }

        private sealed class UntypedSubscription :
            ISubscription,
            IDisposable
        {
            private readonly Action<IGameplayEvent> handler;
            private readonly Action<ISubscription> remove;

            private bool isDisposed;

            public string EventType { get; }

            public UntypedSubscription(
                string eventType,
                Action<IGameplayEvent> handler,
                Action<ISubscription> remove)
            {
                EventType = eventType;
                this.handler = handler;
                this.remove = remove;
            }

            public void Invoke(IGameplayEvent gameplayEvent)
            {
                handler(gameplayEvent);
            }

            public void Dispose()
            {
                if (isDisposed)
                    return;

                isDisposed = true;
                remove(this);
            }
        }
    }
}
