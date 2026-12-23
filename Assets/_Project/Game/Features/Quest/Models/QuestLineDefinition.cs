using System.Collections.Generic;

namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestLineDefinition
    {
        public string Id { get; }
        public string TitleKey { get; }
        public QuestLineType Type { get; }
        public IReadOnlyList<string> RootQuestIds { get; }

        public QuestLineDefinition(
            string id,
            string titleKey,
            QuestLineType type,
            IReadOnlyList<string> rootQuestIds)
        {
            Id = id;
            TitleKey = titleKey;
            Type = type;
            RootQuestIds = rootQuestIds;
        }
    }
}