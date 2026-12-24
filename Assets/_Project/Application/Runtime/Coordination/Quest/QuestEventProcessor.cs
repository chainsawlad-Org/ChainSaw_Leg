
using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Quest;
using ChainSawLeg.Game.Shared;

namespace ChainSawLeg.Coordination.Runtime
{
    public sealed class QuestEventProcessor : IDisposable
    {
        private readonly MissionProgressionService questService;
        private readonly IGameplayEventSubscriber eventSubscriber;
        private readonly IGameplayEventHistory eventHistory;

        private readonly Dictionary<ObjectiveKey, ObjectiveSubscription>
            objectiveSubscriptions =
                new Dictionary<ObjectiveKey, ObjectiveSubscription>();

        private bool isDisposed;

        public QuestEventProcessor(
            MissionProgressionService questService,
            IGameplayEventSubscriber eventSubscriber,
            IGameplayEventHistory eventHistory)
        {
            this.questService = questService
                ?? throw new ArgumentNullException(nameof(questService));

            this.eventSubscriber = eventSubscriber
                ?? throw new ArgumentNullException(nameof(eventSubscriber));

            this.eventHistory = eventHistory
                ?? throw new ArgumentNullException(nameof(eventHistory));

            questService.ObjectiveActivated += OnObjectiveActivated;
            questService.QuestObjectiveCompleted += OnQuestObjectiveCompleted;
            questService.QuestStepCompleted += OnQuestStepCompleted;
            questService.QuestStatusChanged += OnQuestStatusChanged;
        }

        private void OnObjectiveActivated(
            QuestObjectiveActivation activation)
        {
            ThrowIfDisposed();

            if (activation == null)
            {
                throw new ArgumentNullException(nameof(activation));
            }

            ObjectiveKey key = new ObjectiveKey(
                activation.QuestId,
                activation.StepId,
                activation.ObjectiveId);

            // Защита от повторной регистрации одного Objective.
            RemoveObjectiveSubscription(key);

            IDisposable eventSubscription =
                eventSubscriber.Subscribe(
                    activation.EventType,
                    gameplayEvent => OnGameplayEvent(key, gameplayEvent));

            GameplayEventHistoryCursor cursor;

            try
            {
                cursor = eventHistory.CaptureCursor();
            }
            catch
            {
                eventSubscription.Dispose();
                throw;
            }

            ObjectiveSubscription subscription =
                new ObjectiveSubscription(
                    activation,
                    cursor,
                    eventSubscription);

            objectiveSubscriptions.Add(key, subscription);

            switch (activation.PastEventPolicy)
            {
                case PastEventPolicy.CurrentOnly:
                    break;

                case PastEventPolicy.IncludeHistory:
                    ProcessHistoricalEvents(key, subscription);
                    break;

                default:
                    RemoveObjectiveSubscription(key);

                    throw new InvalidOperationException(
                        $"Objective '{activation.ObjectiveId}' " +
                        "has an unsupported PastEventPolicy.");
            }
        }

        private void ProcessHistoricalEvents(
            ObjectiveKey key,
            ObjectiveSubscription subscription)
        {
            IReadOnlyList<IGameplayEvent> historicalEvents =
                eventHistory.GetEventsBefore(
                    subscription.Activation.EventType,
                    subscription.Cursor);

            foreach (IGameplayEvent gameplayEvent in historicalEvents)
            {
                // Objective мог завершиться при обработке
                // предыдущего исторического события.
                if (!IsCurrentSubscription(key, subscription))
                    break;

                ProcessGameplayEvent(
                    subscription.Activation,
                    gameplayEvent);
            }
        }

        private void OnGameplayEvent(
            ObjectiveKey key,
            IGameplayEvent gameplayEvent)
        {
            if (isDisposed || gameplayEvent == null)
                return;

            if (!objectiveSubscriptions.TryGetValue(
                    key,
                    out ObjectiveSubscription subscription))
            {
                return;
            }

            ProcessGameplayEvent(
                subscription.Activation,
                gameplayEvent);
        }

        private void ProcessGameplayEvent(
            QuestObjectiveActivation activation,
            IGameplayEvent gameplayEvent)
        {
            if (gameplayEvent == null)
                return;

            if (!(gameplayEvent.Data is IGameplayEventTargetData targetData))
                return;

            if (!string.Equals(
                    targetData.TargetId,
                    activation.TargetId,
                    StringComparison.Ordinal))
            {
                return;
            }

            questService.AddObjectiveProgress(
                activation.QuestId,
                activation.StepId,
                activation.ObjectiveId,
                1);
        }

        private void OnQuestObjectiveCompleted(
            string questId,
            string stepId,
            string objectiveId)
        {
            if (isDisposed)
                return;

            RemoveObjectiveSubscription(
                new ObjectiveKey(
                    questId,
                    stepId,
                    objectiveId));
        }

        private void OnQuestStepCompleted(
            string questId,
            string stepId)
        {
            if (isDisposed)
                return;

            RemoveStepSubscriptions(
                questId,
                stepId);
        }

        private void OnQuestStatusChanged(
            string questId,
            QuestStatus previousStatus,
            QuestStatus newStatus)
        {
            if (isDisposed)
                return;

            if (newStatus == QuestStatus.InProgress)
                return;

            RemoveQuestSubscriptions(questId);
        }

        private void RemoveObjectiveSubscription(
            ObjectiveKey key)
        {
            if (!objectiveSubscriptions.TryGetValue(
                    key,
                    out ObjectiveSubscription subscription))
            {
                return;
            }

            objectiveSubscriptions.Remove(key);

            subscription.Dispose();
        }

        private void RemoveStepSubscriptions(
            string questId,
            string stepId)
        {
            var keysToRemove = new List<ObjectiveKey>();

            foreach (KeyValuePair<ObjectiveKey, ObjectiveSubscription> entry
                     in objectiveSubscriptions)
            {
                if (entry.Key.MatchesStep(questId, stepId))
                {
                    keysToRemove.Add(entry.Key);
                }
            }

            foreach (ObjectiveKey key in keysToRemove)
            {
                RemoveObjectiveSubscription(key);
            }
        }

        private void RemoveQuestSubscriptions(string questId)
        {
            var keysToRemove = new List<ObjectiveKey>();

            foreach (KeyValuePair<ObjectiveKey, ObjectiveSubscription> entry
                     in objectiveSubscriptions)
            {
                if (entry.Key.MatchesQuest(questId))
                {
                    keysToRemove.Add(entry.Key);
                }
            }

            foreach (ObjectiveKey key in keysToRemove)
            {
                RemoveObjectiveSubscription(key);
            }
        }

        private bool IsCurrentSubscription(
            ObjectiveKey key,
            ObjectiveSubscription subscription)
        {
            return objectiveSubscriptions.TryGetValue(
                       key,
                       out ObjectiveSubscription current)
                   && ReferenceEquals(current, subscription);
        }

        private void ThrowIfDisposed()
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(
                    nameof(QuestEventProcessor));
            }
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;

            questService.ObjectiveActivated -= OnObjectiveActivated;
            questService.QuestObjectiveCompleted -= OnQuestObjectiveCompleted;
            questService.QuestStepCompleted -= OnQuestStepCompleted;
            questService.QuestStatusChanged -= OnQuestStatusChanged;

            foreach (ObjectiveSubscription subscription
                     in objectiveSubscriptions.Values)
            {
                subscription.Dispose();
            }

            objectiveSubscriptions.Clear();
        }

        private readonly struct ObjectiveKey : IEquatable<ObjectiveKey>
        {
            private readonly string questId;
            private readonly string stepId;
            private readonly string objectiveId;

            public ObjectiveKey(
                string questId,
                string stepId,
                string objectiveId)
            {
                this.questId = questId;
                this.stepId = stepId;
                this.objectiveId = objectiveId;
            }

            public bool MatchesQuest(string targetQuestId)
            {
                return string.Equals(
                    questId,
                    targetQuestId,
                    StringComparison.Ordinal);
            }

            public bool MatchesStep(
                string targetQuestId,
                string targetStepId)
            {
                return MatchesQuest(targetQuestId)
                       && string.Equals(
                           stepId,
                           targetStepId,
                           StringComparison.Ordinal);
            }

            public bool Equals(ObjectiveKey other)
            {
                return string.Equals(
                           questId,
                           other.questId,
                           StringComparison.Ordinal)
                       && string.Equals(
                           stepId,
                           other.stepId,
                           StringComparison.Ordinal)
                       && string.Equals(
                           objectiveId,
                           other.objectiveId,
                           StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is ObjectiveKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;

                    hash = hash * 31 +
                           (questId != null ? questId.GetHashCode() : 0);

                    hash = hash * 31 +
                           (stepId != null ? stepId.GetHashCode() : 0);

                    hash = hash * 31 +
                           (objectiveId != null ? objectiveId.GetHashCode() : 0);

                    return hash;
                }
            }
        }

        private sealed class ObjectiveSubscription : IDisposable
        {
            public QuestObjectiveActivation Activation { get; }

            public GameplayEventHistoryCursor Cursor { get; }

            private readonly IDisposable eventSubscription;

            private bool isDisposed;

            public ObjectiveSubscription(
                QuestObjectiveActivation activation,
                GameplayEventHistoryCursor cursor,
                IDisposable eventSubscription)
            {
                Activation = activation;
                Cursor = cursor;
                this.eventSubscription = eventSubscription;
            }

            public void Dispose()
            {
                if (isDisposed)
                    return;

                isDisposed = true;
                eventSubscription.Dispose();
            }
        }
    }
}
