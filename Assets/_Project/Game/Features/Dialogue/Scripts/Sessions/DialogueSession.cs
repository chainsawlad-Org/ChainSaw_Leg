using System;
using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueSession
    {
        public Guid Id { get; }
        public string DialogueId { get; }
        public string NPCId { get; }

        public DialogueFormat Format { get; }
        public DialoguePriority Priority { get; }

        public IDialogueRunner Runner { get; }

        public IReadOnlyCollection<string> Participants { get; }

        public DialogueSessionState State { get; private set; }

        public DialogueEndReason EndReason { get; private set; }

        public InputBlockChannels BlockedInputChannels { get; }

        internal DialogueSession(
            Guid id,
            string dialogueId,
            DialogueFormat format,
            DialoguePriority priority,
            IDialogueRunner runner,
            IReadOnlyCollection<string> participants,
            InputBlockChannels blockedInputChannels,
            string npcId = null)
        {
            Id = id;
            DialogueId = dialogueId;
            NPCId = npcId;

            Format = format;
            Priority = priority;

            Runner = runner
                ?? throw new ArgumentNullException(nameof(runner));

            Participants = participants
                ?? throw new ArgumentNullException(nameof(participants));

            BlockedInputChannels = blockedInputChannels;

            State = DialogueSessionState.Created;
            EndReason = DialogueEndReason.None;
        }

        internal void MarkRunning()
        {
            if (State != DialogueSessionState.Created)
            {
                throw new InvalidOperationException(
                    $"Cannot mark session as running from state {State}.");
            }

            State = DialogueSessionState.Running;
        }

        internal void BeginEnding(DialogueEndReason reason)
        {
            if (reason == DialogueEndReason.None ||
                reason == DialogueEndReason.Completed)
            {
                throw new ArgumentException(
                    "Ending reason must be Interrupted or Cancelled.",
                    nameof(reason));
            }

            if (State == DialogueSessionState.Ending ||
                State == DialogueSessionState.Ended)
            {
                return;
            }

            EndReason = reason;
            State = DialogueSessionState.Ending;
        }

        internal void MarkEnded()
        {
            if (State == DialogueSessionState.Ended)
                return;

            if (EndReason == DialogueEndReason.None)
                EndReason = DialogueEndReason.Completed;

            State = DialogueSessionState.Ended;
        }
    }
}