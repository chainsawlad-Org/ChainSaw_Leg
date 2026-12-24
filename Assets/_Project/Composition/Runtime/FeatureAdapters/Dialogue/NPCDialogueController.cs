
using System;
using System.Collections.Generic;
using ChainSawLeg.Coordination.Runtime;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Features.Quest;
using UnityEngine;

namespace ChainSawLeg.Composition
{
    public sealed class NPCDialogueController : MonoBehaviour
    {
        public enum LaunchMode
        {
            Interact,
            Trigger,
            Event
        }

        public enum RepeatMode
        {
            Once,
            Repeatable
        }

        public enum ConditionType
        {
            Quest,
            Dialogue,
            GameplayEvent
        }

        [Serializable]
        public sealed class Rule
        {
            [SerializeField]
            private string dialogueId;

            [SerializeField]
            private DialogueFormat format = DialogueFormat.Bubble;

            [SerializeField]
            private LaunchMode launchMode = LaunchMode.Interact;

            [SerializeField]
            private int selectionPriority;

            [SerializeField]
            private DialoguePriority sessionPriority = DialoguePriority.Player;

            [SerializeField]
            private string triggerEventType;

            [SerializeField]
            private RepeatMode repeatMode = RepeatMode.Once;

            [SerializeField]
            private List<Condition> conditions = new List<Condition>();

            public string DialogueId => dialogueId;
            public DialogueFormat Format => format;
            public LaunchMode RuleLaunchMode => launchMode;
            public int SelectionPriority => selectionPriority;
            public DialoguePriority SessionPriority => sessionPriority;
            public string TriggerEventType => triggerEventType;
            public RepeatMode RuleRepeatMode => repeatMode;
            public IReadOnlyList<Condition> Conditions => conditions;
        }

        [Serializable]
        public sealed class Condition
        {
            [SerializeField]
            private ConditionType type;

            [SerializeField]
            private bool invert;

            [Header("Quest")]
            [SerializeField]
            private string questId;

            [SerializeField]
            private QuestStatus requiredQuestStatus = QuestStatus.Completed;

            [Header("Dialogue")]
            [SerializeField]
            private string requiredDialogueId;

            [Header("Gameplay Event")]
            [SerializeField]
            private string eventType;

            public ConditionType Type => type;
            public bool Invert => invert;

            public string QuestId => questId;
            public QuestStatus RequiredQuestStatus => requiredQuestStatus;

            public string RequiredDialogueId => requiredDialogueId;
            public string EventType => eventType;
        }

        [Header("NPC")]
        [SerializeField]
        private string npcId;

        [Header("Dialogue Rules")]
        [SerializeField]
        private List<Rule> rules = new List<Rule>();

        public string NPCId => npcId;
        public IReadOnlyList<Rule> Rules => rules;

        public IReadOnlyList<NPCDialogueRuleDefinition>
            CreateRuleDefinitions()
        {
            List<NPCDialogueRuleDefinition> definitions =
                new List<NPCDialogueRuleDefinition>();

            for (int i = 0; i < rules.Count; i++)
            {
                Rule rule = rules[i];

                if (rule == null)
                {
                    definitions.Add(null);
                    continue;
                }

                List<NPCDialogueConditionDefinition> conditions =
                    CreateConditionDefinitions(rule.Conditions);

                definitions.Add(
                    new NPCDialogueRuleDefinition(
                        rule.DialogueId,
                        rule.Format,
                        ConvertLaunchMode(rule.RuleLaunchMode),
                        rule.SelectionPriority,
                        rule.SessionPriority,
                        rule.TriggerEventType,
                        ConvertRepeatMode(rule.RuleRepeatMode),
                        conditions));
            }

            return definitions.AsReadOnly();
        }

        private static List<NPCDialogueConditionDefinition>
            CreateConditionDefinitions(
                IReadOnlyList<Condition> source)
        {
            List<NPCDialogueConditionDefinition> definitions =
                new List<NPCDialogueConditionDefinition>();

            if (source == null)
            {
                return definitions;
            }

            for (int i = 0; i < source.Count; i++)
            {
                Condition condition = source[i];

                if (condition == null)
                {
                    definitions.Add(null);
                    continue;
                }

                definitions.Add(
                    new NPCDialogueConditionDefinition(
                        ConvertConditionType(condition.Type),
                        condition.Invert,
                        condition.QuestId,
                        condition.RequiredQuestStatus,
                        condition.RequiredDialogueId,
                        condition.EventType));
            }

            return definitions;
        }

        private static NPCDialogueLaunchMode ConvertLaunchMode(
            LaunchMode mode)
        {
            switch (mode)
            {
                case LaunchMode.Interact:
                    return NPCDialogueLaunchMode.Interact;

                case LaunchMode.Trigger:
                    return NPCDialogueLaunchMode.Trigger;

                case LaunchMode.Event:
                    return NPCDialogueLaunchMode.Event;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(mode),
                        mode,
                        "Unsupported NPC dialogue launch mode.");
            }
        }

        private static NPCDialogueRepeatMode ConvertRepeatMode(
            RepeatMode mode)
        {
            switch (mode)
            {
                case RepeatMode.Once:
                    return NPCDialogueRepeatMode.Once;

                case RepeatMode.Repeatable:
                    return NPCDialogueRepeatMode.Repeatable;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(mode),
                        mode,
                        "Unsupported NPC dialogue repeat mode.");
            }
        }

        private static NPCDialogueConditionType ConvertConditionType(
            ConditionType type)
        {
            switch (type)
            {
                case ConditionType.Quest:
                    return NPCDialogueConditionType.Quest;

                case ConditionType.Dialogue:
                    return NPCDialogueConditionType.Dialogue;

                case ConditionType.GameplayEvent:
                    return NPCDialogueConditionType.GameplayEvent;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(type),
                        type,
                        "Unsupported NPC dialogue condition type.");
            }
        }
    }
}
