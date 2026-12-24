
using System;
using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class NPCDialogueRuntimeState
    {
        private readonly HashSet<string> completedDialogueIds =
            new HashSet<string>(StringComparer.Ordinal);

        private readonly List<string> completedDialogueIdsOrder =
            new List<string>();

        public string NPCId { get; }

        public IReadOnlyList<string> CompletedDialogueIds =>
            completedDialogueIdsOrder;

        public NPCDialogueRuntimeState(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId))
            {
                throw new ArgumentException(
                    "NPC ID cannot be null, empty or whitespace.",
                    nameof(npcId));
            }

            NPCId = npcId;
        }

        public bool IsDialogueCompleted(string dialogueId)
        {
            ValidateDialogueId(dialogueId);

            return completedDialogueIds.Contains(dialogueId);
        }

        public bool MarkDialogueCompleted(string dialogueId)
        {
            ValidateDialogueId(dialogueId);

            if (!completedDialogueIds.Add(dialogueId))
            {
                return false;
            }

            completedDialogueIdsOrder.Add(dialogueId);

            return true;
        }

        public void RestoreCompletedDialogueIds(
            IEnumerable<string> dialogueIds)
        {
            if (dialogueIds == null)
            {
                throw new ArgumentNullException(nameof(dialogueIds));
            }

            foreach (string dialogueId in dialogueIds)
            {
                MarkDialogueCompleted(dialogueId);
            }
        }

        private static void ValidateDialogueId(string dialogueId)
        {
            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                throw new ArgumentException(
                    "Dialogue ID cannot be null, empty or whitespace.",
                    nameof(dialogueId));
            }
        }
    }
}
