namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestObjectiveActivation
    {
        public string QuestId { get; }
        public string StepId { get; }
        public string ObjectiveId { get; }

        public string EventType { get; }
        public string TargetId { get; }

        public int RequiredCount { get; }

        public PastEventPolicy PastEventPolicy { get; }

        public QuestObjectiveActivation(
            string questId,
            string stepId,
            string objectiveId,
            string eventType,
            string targetId,
            int requiredCount,
            PastEventPolicy pastEventPolicy)
        {
            QuestId = questId;
            StepId = stepId;
            ObjectiveId = objectiveId;
            EventType = eventType;
            TargetId = targetId;
            RequiredCount = requiredCount;
            PastEventPolicy = pastEventPolicy;
        }
    }
}