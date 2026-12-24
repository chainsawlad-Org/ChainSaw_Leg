
using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;

namespace ChainSawLeg.Coordination.Runtime
{
    public sealed class NPCDialogueCoordinator : IDisposable
    {
        private readonly NPCDialogueRuntimeStateStore stateStore;
        private readonly NPCDialogueRuleSelector ruleSelector;
        private readonly IDisposable completionSubscription;

        private bool isDisposed;

        public NPCDialogueCoordinator(
            NPCDialogueRuntimeStateStore stateStore,
            NPCDialogueRuleSelector ruleSelector,
            IGameplayEventSubscriber eventSubscriber)
        {
            this.stateStore = stateStore
                ?? throw new ArgumentNullException(nameof(stateStore));

            this.ruleSelector = ruleSelector
                ?? throw new ArgumentNullException(nameof(ruleSelector));

            if (eventSubscriber == null)
            {
                throw new ArgumentNullException(nameof(eventSubscriber));
            }

            completionSubscription =
                eventSubscriber.Subscribe<DialogueCompletedEventData>(
                    DialogueGameplayEventTypes.Completed,
                    OnDialogueCompleted);
        }

        public NPCDialogueRuleSelectionResult SelectRule(
            string npcId,
            IReadOnlyList<NPCDialogueRuleDefinition> rules,
            NPCDialogueLaunchMode launchMode)
        {
            ThrowIfDisposed();

            NPCDialogueRuntimeState state =
                stateStore.GetOrCreate(npcId);

            return ruleSelector.Select(
                rules,
                launchMode,
                state);
        }

        public NPCDialogueRuntimeState GetRuntimeState(string npcId)
        {
            ThrowIfDisposed();

            return stateStore.GetOrCreate(npcId);
        }

        private void OnDialogueCompleted(
            GameplayEvent<DialogueCompletedEventData> gameplayEvent)
        {
            if (isDisposed || gameplayEvent == null)
                return;

            DialogueCompletedEventData data = gameplayEvent.Data;

            if (data == null)
                return;

            if (string.IsNullOrWhiteSpace(data.NPCId))
                return;

            NPCDialogueRuntimeState state =
                stateStore.GetOrCreate(data.NPCId);

            state.MarkDialogueCompleted(data.DialogueId);
        }

        private void ThrowIfDisposed()
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(
                    nameof(NPCDialogueCoordinator));
            }
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;
            completionSubscription?.Dispose();
        }
    }
}
