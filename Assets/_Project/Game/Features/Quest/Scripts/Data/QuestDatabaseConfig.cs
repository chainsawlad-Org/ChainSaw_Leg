
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Quest
{
    [CreateAssetMenu(
        fileName = "QuestDatabaseConfig",
        menuName = "ChainSawLeg/Quest/Quest Database")]
    public sealed class QuestDatabaseConfig : ScriptableObject
    {
        [field: SerializeField]
        public List<QuestLineEntry> QuestLines { get; private set; } =
            new List<QuestLineEntry>();

        [field: SerializeField]
        public List<QuestEntry> Quests { get; private set; } =
            new List<QuestEntry>();

        [Serializable]
        public sealed class QuestLineEntry
        {
            public string id;
            public string titleKey;

            public QuestLineType type;

            public List<string> rootQuestIds =
                new List<string>();
        }

        [Serializable]
        public sealed class QuestEntry
        {
            public string id;

            public string titleKey;
            public string descriptionKey;

            public string parentQuestId;

            public List<string> childQuestIds =
                new List<string>();

            public List<string> prerequisiteQuestIds =
                new List<string>();

            public QuestActivationPolicy activationPolicy;

            public QuestCompletionPolicy completionPolicy;

            public bool startOnGameStart;

            public List<QuestStepEntry> steps =
                new List<QuestStepEntry>();
        }

        [Serializable]
        public sealed class QuestStepEntry
        {
            public string id;

            public string titleKey;
            public string descriptionKey;

            public ObjectiveCompletionPolicy completionPolicy;

            public List<QuestObjectiveEntry> objectives =
                new List<QuestObjectiveEntry>();
        }

        [Serializable]
        public sealed class QuestObjectiveEntry
        {
            public string id;

            public string descriptionKey;

            public string eventType;
            public string targetId;

            public int requiredCount = 1;

            public PastEventPolicy pastEventPolicy;
        }
    }
}
