
using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;

namespace ChainSawLeg.Coordination.Runtime
{
    public enum NPCDialogueRuleSelectionStatus
    {
        Selected,
        NoAvailableRule,
        Ambiguous
    }

    public sealed class NPCDialogueRuleSelectionResult
    {
        public NPCDialogueRuleSelectionStatus Status { get; }
        public NPCDialogueRuleDefinition SelectedRule { get; }

        public IReadOnlyList<NPCDialogueRuleDefinition> ConflictingRules
        {
            get;
        }

        public bool HasSelection =>
            Status == NPCDialogueRuleSelectionStatus.Selected;

        internal NPCDialogueRuleSelectionResult(
            NPCDialogueRuleSelectionStatus status,
            NPCDialogueRuleDefinition selectedRule,
            IReadOnlyList<NPCDialogueRuleDefinition> conflictingRules)
        {
            Status = status;
            SelectedRule = selectedRule;
            ConflictingRules = conflictingRules;
        }
    }

    public sealed class NPCDialogueRuleSelector
    {
        private readonly NPCDialogueConditionEvaluator conditionEvaluator;

        public NPCDialogueRuleSelector(
            NPCDialogueConditionEvaluator conditionEvaluator)
        {
            this.conditionEvaluator =
                conditionEvaluator ??
                throw new ArgumentNullException(
                    nameof(conditionEvaluator));
        }

        public NPCDialogueRuleSelectionResult Select(
            IReadOnlyList<NPCDialogueRuleDefinition> rules,
            NPCDialogueLaunchMode launchMode,
            NPCDialogueRuntimeState npcState)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (npcState == null)
            {
                throw new ArgumentNullException(nameof(npcState));
            }

            NPCDialogueRuleDefinition selectedRule = null;
            List<NPCDialogueRuleDefinition> conflictingRules =
                new List<NPCDialogueRuleDefinition>();

            int highestPriority = int.MinValue;

            for (int i = 0; i < rules.Count; i++)
            {
                NPCDialogueRuleDefinition rule = rules[i];

                if (rule == null ||
                    rule.LaunchMode != launchMode)
                {
                    continue;
                }

                if (!IsAvailable(rule, npcState))
                {
                    continue;
                }

                if (rule.SelectionPriority > highestPriority)
                {
                    highestPriority = rule.SelectionPriority;

                    selectedRule = rule;
                    conflictingRules.Clear();
                    conflictingRules.Add(rule);
                }
                else if (rule.SelectionPriority == highestPriority)
                {
                    conflictingRules.Add(rule);
                }
            }

            if (conflictingRules.Count == 0)
            {
                return new NPCDialogueRuleSelectionResult(
                    NPCDialogueRuleSelectionStatus.NoAvailableRule,
                    null,
                    Array.Empty<NPCDialogueRuleDefinition>());
            }

            if (conflictingRules.Count > 1)
            {
                return new NPCDialogueRuleSelectionResult(
                    NPCDialogueRuleSelectionStatus.Ambiguous,
                    null,
                    conflictingRules.AsReadOnly());
            }

            return new NPCDialogueRuleSelectionResult(
                NPCDialogueRuleSelectionStatus.Selected,
                selectedRule,
                Array.Empty<NPCDialogueRuleDefinition>());
        }

        private bool IsAvailable(
            NPCDialogueRuleDefinition rule,
            NPCDialogueRuntimeState npcState)
        {
            if (string.IsNullOrWhiteSpace(rule.DialogueId))
            {
                return false;
            }

            if (rule.RepeatMode == NPCDialogueRepeatMode.Once &&
                npcState.IsDialogueCompleted(rule.DialogueId))
            {
                return false;
            }

            return conditionEvaluator.Evaluate(
                rule.Conditions,
                npcState);
        }
    }
}
