using System.Collections.Generic;

namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestStepDefinition
    {
        public string Id { get; }
        public string TitleKey { get; }
        public string DescriptionKey { get; }

        public ObjectiveCompletionPolicy CompletionPolicy { get; }

        public IReadOnlyList<QuestObjectiveDefinition> Objectives { get; }

        public QuestStepDefinition(
            string id,
            string titleKey,
            string descriptionKey,
            ObjectiveCompletionPolicy completionPolicy,
            IReadOnlyList<QuestObjectiveDefinition> objectives)
        {
            Id = id;
            TitleKey = titleKey;
            DescriptionKey = descriptionKey;
            CompletionPolicy = completionPolicy;
            Objectives = objectives;
        }
    }
}