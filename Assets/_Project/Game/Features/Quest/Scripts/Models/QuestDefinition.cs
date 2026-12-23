using System.Collections.Generic;

namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestDefinition
    {
        public string Id { get; }
        public string TitleKey { get; }
        public string DescriptionKey { get; }

        public string ParentQuestId { get; }

        public IReadOnlyList<string> ChildQuestIds { get; }
        public IReadOnlyList<string> PrerequisiteQuestIds { get; }

        public QuestActivationPolicy ActivationPolicy { get; }
        public QuestCompletionPolicy CompletionPolicy { get; }

        public IReadOnlyList<QuestStepDefinition> Steps { get; }

        public QuestDefinition(
            string id,
            string titleKey,
            string descriptionKey,
            string parentQuestId,
            IReadOnlyList<string> childQuestIds,
            IReadOnlyList<string> prerequisiteQuestIds,
            QuestActivationPolicy activationPolicy,
            QuestCompletionPolicy completionPolicy,
            IReadOnlyList<QuestStepDefinition> steps)
        {
            Id = id;
            TitleKey = titleKey;
            DescriptionKey = descriptionKey;
            ParentQuestId = parentQuestId;
            ChildQuestIds = childQuestIds;
            PrerequisiteQuestIds = prerequisiteQuestIds;
            ActivationPolicy = activationPolicy;
            CompletionPolicy = completionPolicy;
            Steps = steps;
        }
    }
}