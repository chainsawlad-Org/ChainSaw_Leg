using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Quest
{
    [CreateAssetMenu(
        fileName = "QuestDatabaseConfig",
        menuName = "ChainSawLeg/Quest/Quest Database Config")]
    public sealed class QuestDatabaseConfig : ScriptableObject
    {
        [SerializeField]
        private List<QuestLineEntry> questLines = new();

        [SerializeField]
        private List<QuestEntry> quests = new();

        public IReadOnlyList<QuestLineEntry> QuestLines => questLines;
        public IReadOnlyList<QuestEntry> Quests => quests;

        [Serializable]
        public sealed class QuestLineEntry
        {
            public string id;
            public string titleKey;
            public QuestLineType type;
            public List<string> rootQuestIds = new();
        }

        [Serializable]
        public sealed class QuestEntry
        {
            public string id;

            public string titleKey;
            public string descriptionKey;

            public string parentQuestId;

            public bool startOnGameStart;

            public List<string> childQuestIds = new();
            public List<string> prerequisiteQuestIds = new();

            public QuestActivationPolicy activationPolicy;
            public QuestCompletionPolicy completionPolicy;

            public List<QuestStepEntry> steps = new();
        }

        [Serializable]
        public sealed class QuestStepEntry
        {
            public string id;

            public string titleKey;
            public string descriptionKey;

            public ObjectiveCompletionPolicy completionPolicy;

            public List<QuestObjectiveEntry> objectives = new();
        }

        [Serializable]
        public sealed class QuestObjectiveEntry
        {
            public string id;
            public string descriptionKey;

            public string eventType;
            public string targetId;

            [Min(1)]
            public int requiredCount = 1;

            public PastEventPolicy pastEventPolicy;
        }
    }
}