
using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;

namespace ChainSawLeg.Coordination.Runtime
{
    public sealed class NPCDialogueCoordinator
    {
        private readonly NPCDialogueRuntimeStateStore stateStore;
        private readonly NPCDialogueRuleSelector ruleSelector;

        public NPCDialogueCoordinator(
            NPCDialogueRuntimeStateStore stateStore,
            NPCDialogueRuleSelector ruleSelector)
        {
            this.stateStore = stateStore ??
                throw new ArgumentNullException(nameof(stateStore));

            this.ruleSelector = ruleSelector ??
                throw new ArgumentNullException(nameof(ruleSelector));
        }

        public NPCDialogueRuleSelectionResult SelectRule(
            string npcId,
            IReadOnlyList<NPCDialogueRuleDefinition> rules,
            NPCDialogueLaunchMode launchMode)
        {
            if (string.IsNullOrWhiteSpace(npcId))
            {
                throw new ArgumentException(
                    "NPC ID cannot be null, empty or whitespace.",
                    nameof(npcId));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            NPCDialogueRuntimeState npcState =
                stateStore.GetOrCreate(npcId);

            return ruleSelector.Select(
                rules,
                launchMode,
                npcState);
        }

        public NPCDialogueRuntimeState GetRuntimeState(string npcId)
        {
            return stateStore.GetOrCreate(npcId);
        }
    }
}
