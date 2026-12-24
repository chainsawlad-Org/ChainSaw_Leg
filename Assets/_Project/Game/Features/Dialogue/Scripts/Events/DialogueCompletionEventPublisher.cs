using System;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;

namespace ChainSawLeg.Coordination.Runtime
{
    public sealed class DialogueCompletionEventPublisher : IDisposable
    {
        private const string SourceId = "DialogueCompletionEventPublisher";

        private readonly IDialogueManager dialogueManager;
        private readonly IGameplayEventPublisher eventPublisher;

        private bool isDisposed;

        public DialogueCompletionEventPublisher(
            IDialogueManager dialogueManager,
            IGameplayEventPublisher eventPublisher)
        {
            this.dialogueManager = dialogueManager
                ?? throw new ArgumentNullException(nameof(dialogueManager));

            this.eventPublisher = eventPublisher
                ?? throw new ArgumentNullException(nameof(eventPublisher));

            this.dialogueManager.SessionEnded += OnSessionEnded;
        }

        private void OnSessionEnded(DialogueSession session)
        {
            if (isDisposed || session == null)
                return;

            if (session.EndReason != DialogueEndReason.Completed)
                return;

            DialogueCompletedEventData data =
                new DialogueCompletedEventData(
                    session.DialogueId,
                    session.NPCId,
                    session.Id);

            eventPublisher.Publish(
                DialogueGameplayEventTypes.Completed,
                SourceId,
                data);
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;

            dialogueManager.SessionEnded -= OnSessionEnded;
        }
    }
}