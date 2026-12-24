
using System;
using ChainSawLeg.Features.Quest;
using ChainSawLeg.Game.Shared;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ChainSawLeg.Composition
{
    public sealed class QuestStartupInitializer : IApplicationService
    {
        private readonly QuestDatabaseConfig questDatabaseConfig;
        private readonly MissionProgressionService questService;

        public QuestStartupInitializer(
            QuestDatabaseConfig questDatabaseConfig,
            MissionProgressionService questService)
        {
            this.questDatabaseConfig = questDatabaseConfig;
            this.questService = questService;
        }

        public UniTask Initialize()
        {
            ValidateConfiguration();

            RegisterQuestLines();
            RegisterQuests();

            questService.Initialize();

            StartQuestsOnGameStart();

            Debug.Log(
                "[QuestStartupInitializer] Initialized " +
                $"{questDatabaseConfig.QuestLines.Count} quest lines and " +
                $"{questDatabaseConfig.Quests.Count} quests.");

            return UniTask.CompletedTask;
        }

        public UniTask Dispose()
        {
            return UniTask.CompletedTask;
        }

        private void ValidateConfiguration()
        {
            if (questDatabaseConfig == null)
            {
                throw new InvalidOperationException(
                    "QuestDatabaseConfig is not available.");
            }

            if (questDatabaseConfig.QuestLines == null)
            {
                throw new InvalidOperationException(
                    "QuestDatabaseConfig.QuestLines is null.");
            }

            if (questDatabaseConfig.Quests == null)
            {
                throw new InvalidOperationException(
                    "QuestDatabaseConfig.Quests is null.");
            }
        }

        private void RegisterQuestLines()
        {
            foreach (QuestDatabaseConfig.QuestLineEntry entry
                     in questDatabaseConfig.QuestLines)
            {
                if (entry == null)
                {
                    throw new InvalidOperationException(
                        "QuestDatabaseConfig contains a null quest line.");
                }

                questService.RegisterQuestLine(
                    new QuestLineDefinition(
                        id: entry.id,
                        titleKey: entry.titleKey,
                        type: entry.type,
                        rootQuestIds: entry.rootQuestIds
                    )
                );
            }
        }

        private void RegisterQuests()
        {
            foreach (QuestDatabaseConfig.QuestEntry entry
                     in questDatabaseConfig.Quests)
            {
                if (entry == null)
                {
                    throw new InvalidOperationException(
                        "QuestDatabaseConfig contains a null quest.");
                }

                questService.RegisterQuest(
                    CreateQuestDefinition(entry)
                );
            }
        }

        private QuestDefinition CreateQuestDefinition(
            QuestDatabaseConfig.QuestEntry entry)
        {
            return new QuestDefinition(
                id: entry.id,
                titleKey: entry.titleKey,
                descriptionKey: entry.descriptionKey,

                parentQuestId: string.IsNullOrWhiteSpace(entry.parentQuestId)
                    ? null
                    : entry.parentQuestId,

                childQuestIds: entry.childQuestIds,
                prerequisiteQuestIds: entry.prerequisiteQuestIds,

                activationPolicy: entry.activationPolicy,
                completionPolicy: entry.completionPolicy,

                steps: CreateSteps(entry.steps)
            );
        }

        private QuestStepDefinition[] CreateSteps(
            System.Collections.Generic.List<QuestDatabaseConfig.QuestStepEntry>
                entries)
        {
            if (entries == null)
            {
                throw new InvalidOperationException(
                    "Quest contains a null Steps collection.");
            }

            var result =
                new QuestStepDefinition[entries.Count];

            for (int i = 0; i < entries.Count; i++)
            {
                QuestDatabaseConfig.QuestStepEntry entry = entries[i];

                if (entry == null)
                {
                    throw new InvalidOperationException(
                        "Quest contains a null step entry.");
                }

                result[i] = new QuestStepDefinition(
                    id: entry.id,
                    titleKey: entry.titleKey,
                    descriptionKey: entry.descriptionKey,
                    completionPolicy: entry.completionPolicy,
                    objectives: CreateObjectives(entry.objectives)
                );
            }

            return result;
        }

        private QuestObjectiveDefinition[] CreateObjectives(
            System.Collections.Generic.List<
                QuestDatabaseConfig.QuestObjectiveEntry> entries)
        {
            if (entries == null)
            {
                throw new InvalidOperationException(
                    "Quest step contains a null Objectives collection.");
            }

            var result =
                new QuestObjectiveDefinition[entries.Count];

            for (int i = 0; i < entries.Count; i++)
            {
                QuestDatabaseConfig.QuestObjectiveEntry entry = entries[i];

                if (entry == null)
                {
                    throw new InvalidOperationException(
                        "Quest step contains a null objective entry.");
                }

                result[i] = new QuestObjectiveDefinition(
                    id: entry.id,
                    descriptionKey: entry.descriptionKey,
                    eventType: entry.eventType,
                    targetId: entry.targetId,
                    requiredCount: entry.requiredCount,
                    pastEventPolicy: entry.pastEventPolicy
                );
            }

            return result;
        }

        private void StartQuestsOnGameStart()
        {
            foreach (QuestDatabaseConfig.QuestEntry entry
                     in questDatabaseConfig.Quests)
            {
                if (!entry.startOnGameStart)
                    continue;

                QuestStatus currentStatus =
                    questService.GetStatus(entry.id);

                if (currentStatus == QuestStatus.InProgress)
                    continue;

                bool started =
                    questService.StartQuestOnGameStart(entry.id);

                if (!started)
                {
                    throw new InvalidOperationException(
                        $"Could not start quest '{entry.id}'. " +
                        $"Current status: {questService.GetStatus(entry.id)}.");
                }
            }
        }
    }
}
