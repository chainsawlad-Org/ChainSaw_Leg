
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
            if (questDatabaseConfig == null)
            {
                throw new InvalidOperationException(
                    "QuestDatabaseConfig is not available.");
            }

            RegisterQuestLines();
            RegisterQuests();

            questService.Initialize();

            StartInitialQuests();

            Debug.Log(
                $"[QuestStartupInitializer] Initialized " +
                $"{questDatabaseConfig.QuestLines.Count} quest lines and " +
                $"{questDatabaseConfig.Quests.Count} quests.");

            return UniTask.CompletedTask;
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
            System.Collections.Generic.IReadOnlyList<
                QuestDatabaseConfig.QuestStepEntry> entries)
        {
            if (entries == null)
            {
                return Array.Empty<QuestStepDefinition>();
            }

            QuestStepDefinition[] steps =
                new QuestStepDefinition[entries.Count];

            for (int i = 0; i < entries.Count; i++)
            {
                QuestDatabaseConfig.QuestStepEntry entry = entries[i];

                if (entry == null)
                {
                    throw new InvalidOperationException(
                        $"Quest contains a null step at index {i}.");
                }

                steps[i] = new QuestStepDefinition(
                    id: entry.id,
                    titleKey: entry.titleKey,
                    descriptionKey: entry.descriptionKey,
                    completionPolicy: entry.completionPolicy,
                    objectives: CreateObjectives(entry.objectives)
                );
            }

            return steps;
        }

        private QuestObjectiveDefinition[] CreateObjectives(
            System.Collections.Generic.IReadOnlyList<
                QuestDatabaseConfig.QuestObjectiveEntry> entries)
        {
            if (entries == null)
            {
                return Array.Empty<QuestObjectiveDefinition>();
            }

            QuestObjectiveDefinition[] objectives =
                new QuestObjectiveDefinition[entries.Count];

            for (int i = 0; i < entries.Count; i++)
            {
                QuestDatabaseConfig.QuestObjectiveEntry entry = entries[i];

                if (entry == null)
                {
                    throw new InvalidOperationException(
                        $"Step contains a null objective at index {i}.");
                }

                objectives[i] = new QuestObjectiveDefinition(
                    id: entry.id,
                    descriptionKey: entry.descriptionKey,
                    eventType: entry.eventType,
                    targetId: entry.targetId,
                    requiredCount: entry.requiredCount,
                    pastEventPolicy: entry.pastEventPolicy
                );
            }

            return objectives;
        }

        private void StartInitialQuests()
        {
            foreach (QuestDatabaseConfig.QuestEntry entry
                     in questDatabaseConfig.Quests)
            {
                if (!entry.startOnGameStart)
                {
                    continue;
                }

                bool started = questService.StartQuest(entry.id);

                if (!started)
                {
                    throw new InvalidOperationException(
                        $"Could not start quest '{entry.id}'. " +
                        $"Current status: {questService.GetStatus(entry.id)}.");
                }
            }
        }

        public UniTask Dispose()
        {
            return UniTask.CompletedTask;
        }
    }
}
