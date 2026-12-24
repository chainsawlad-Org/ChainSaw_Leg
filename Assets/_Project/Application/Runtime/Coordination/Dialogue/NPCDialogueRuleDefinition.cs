
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;

namespace ChainSawLeg.Coordination.Runtime
{
    public enum NPCDialogueLaunchMode
    {
        Interact,
        Trigger,
        Event
    }

    public enum NPCDialogueRepeatMode
    {
        Once,
        Repeatable
    }

    public sealed class NPCDialogueRuleDefinition
    {
        public string DialogueId { get; }
        public DialogueFormat Format { get; }
        public NPCDialogueLaunchMode LaunchMode { get; }
        public int SelectionPriority { get; }
        public DialoguePriority SessionPriority { get; }
        public string TriggerEventType { get; }
        public NPCDialogueRepeatMode RepeatMode { get; }

        public IReadOnlyList<NPCDialogueConditionDefinition> Conditions
        {
            get;
        }

        public NPCDialogueRuleDefinition(
            string dialogueId,
            DialogueFormat format,
            NPCDialogueLaunchMode launchMode,
            int selectionPriority,
            DialoguePriority sessionPriority,
            string triggerEventType,
            NPCDialogueRepeatMode repeatMode,
            IReadOnlyList<NPCDialogueConditionDefinition> conditions)
        {
            DialogueId = dialogueId;
            Format = format;
            LaunchMode = launchMode;
            SelectionPriority = selectionPriority;
            SessionPriority = sessionPriority;
            TriggerEventType = triggerEventType;
            RepeatMode = repeatMode;
            Conditions = conditions;
        }
    }
}
