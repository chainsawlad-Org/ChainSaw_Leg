namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestObjectiveDefinition
    {
        public string Id { get; }
        public string DescriptionKey { get; }

        public string EventType { get; }
        public string TargetId { get; }

        public int RequiredCount { get; }

        public PastEventPolicy PastEventPolicy { get; }

        public QuestObjectiveDefinition(
            string id,
            string descriptionKey,
            string eventType,
            string targetId,
            int requiredCount,
            PastEventPolicy pastEventPolicy)
        {
            Id = id;
            DescriptionKey = descriptionKey;
            EventType = eventType;
            TargetId = targetId;
            RequiredCount = requiredCount;
            PastEventPolicy = pastEventPolicy;
        }
    }
}