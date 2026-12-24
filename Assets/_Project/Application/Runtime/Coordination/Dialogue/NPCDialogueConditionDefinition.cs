
using ChainSawLeg.Features.Quest;

namespace ChainSawLeg.Coordination.Runtime
{
    public enum NPCDialogueConditionType
    {
        Quest,
        Dialogue,
        GameplayEvent
    }

    public sealed class NPCDialogueConditionDefinition
    {
        public NPCDialogueConditionType Type { get; }
        public bool Invert { get; }

        public string QuestId { get; }
        public QuestStatus RequiredQuestStatus { get; }

        public string DialogueId { get; }

        public string EventType { get; }

        public NPCDialogueConditionDefinition(
            NPCDialogueConditionType type,
            bool invert,
            string questId = null,
            QuestStatus requiredQuestStatus = QuestStatus.Completed,
            string dialogueId = null,
            string eventType = null)
        {
            Type = type;
            Invert = invert;

            QuestId = questId;
            RequiredQuestStatus = requiredQuestStatus;

            DialogueId = dialogueId;

            EventType = eventType;
        }
    }
}
