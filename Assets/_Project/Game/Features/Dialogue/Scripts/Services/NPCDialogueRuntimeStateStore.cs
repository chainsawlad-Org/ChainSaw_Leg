
using System;
using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class NPCDialogueRuntimeStateStore
    {
        private readonly Dictionary<string, NPCDialogueRuntimeState> states =
            new Dictionary<string, NPCDialogueRuntimeState>(
                StringComparer.Ordinal);

        public NPCDialogueRuntimeState GetOrCreate(string npcId)
        {
            ValidateNPCId(npcId);

            if (states.TryGetValue(npcId, out NPCDialogueRuntimeState state))
            {
                return state;
            }

            state = new NPCDialogueRuntimeState(npcId);
            states.Add(npcId, state);

            return state;
        }

        public bool TryGet(
            string npcId,
            out NPCDialogueRuntimeState state)
        {
            ValidateNPCId(npcId);

            return states.TryGetValue(npcId, out state);
        }

        public bool Contains(string npcId)
        {
            ValidateNPCId(npcId);

            return states.ContainsKey(npcId);
        }

        public void Restore(
            string npcId,
            IEnumerable<string> completedDialogueIds)
        {
            ValidateNPCId(npcId);

            if (completedDialogueIds == null)
            {
                throw new ArgumentNullException(
                    nameof(completedDialogueIds));
            }

            NPCDialogueRuntimeState state = GetOrCreate(npcId);

            state.RestoreCompletedDialogueIds(completedDialogueIds);
        }

        private static void ValidateNPCId(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId))
            {
                throw new ArgumentException(
                    "NPC ID cannot be null, empty or whitespace.",
                    nameof(npcId));
            }
        }
    }
}
