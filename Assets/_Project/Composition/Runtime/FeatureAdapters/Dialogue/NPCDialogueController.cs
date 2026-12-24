
using System;
using System.Collections.Generic;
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
    }
}
