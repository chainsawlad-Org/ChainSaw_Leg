using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueSession
    {
        private readonly ReadOnlyCollection<string> participants;

        public string Id { get; }
        public string DialogueId { get; }

        public DialogueFormat Format { get; }
        public DialoguePriority Priority { get; }

        public IDialogueRunner Runner { get; }

        public IReadOnlyCollection<string> Participants => participants;

        public DialogueSessionState State { get; private set; } =
            DialogueSessionState.Created;

        public DialogueEndReason EndReason { get; private set; } =
            DialogueEndReason.None;

        public InputBlockChannels BlockedInputChannels { get; }

        internal DialogueSession(
            string id,
            string dialogueId,
            DialogueFormat format,
            DialoguePriority priority,
            IDialogueRunner runner,
            IReadOnlyCollection<string> participants,
            InputBlockChannels blockedInputChannels)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Session ID cannot be empty.", nameof(id));

            if (string.IsNullOrWhiteSpace(dialogueId))
                throw new ArgumentException("Dialogue ID cannot be empty.", nameof(dialogueId));

            Id = id;
            DialogueId = dialogueId;
            Format = format;
            Priority = priority;

            Runner = runner
                ?? throw new ArgumentNullException(nameof(runner));

            if (participants == null)
                throw new ArgumentNullException(nameof(participants));

            this.participants = new ReadOnlyCollection<string>(
                new List<string>(participants));

            BlockedInputChannels = blockedInputChannels;
        }

        internal void MarkRunning()
        {
            if (State != DialogueSessionState.Created)
            {
                throw new InvalidOperationException(
                    $"Cannot mark session as running from state '{State}'.");
            }

            State = DialogueSessionState.Running;
        }

        internal void BeginEnding(DialogueEndReason reason)
        {
            if (reason == DialogueEndReason.None)
            {
                throw new ArgumentException(
                    "End reason cannot be None.",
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
            if (State != DialogueSessionState.Ending)
            {
                throw new InvalidOperationException(
                    $"Cannot mark session as ended from state '{State}'.");
            }

            State = DialogueSessionState.Ended;
        }
    }
}