
using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Features.Quest;
using ChainSawLeg.Game.Shared;

namespace ChainSawLeg.Coordination.Runtime
{
    public sealed class NPCDialogueConditionEvaluator
    {
        private readonly MissionProgressionService missionProgressionService;
        private readonly IGameplayEventHistory gameplayEventHistory;

        public NPCDialogueConditionEvaluator(
            MissionProgressionService missionProgressionService,
            IGameplayEventHistory gameplayEventHistory)
        {
            this.missionProgressionService =
                missionProgressionService ??
                throw new ArgumentNullException(
                    nameof(missionProgressionService));

            this.gameplayEventHistory =
                gameplayEventHistory ??
                throw new ArgumentNullException(
                    nameof(gameplayEventHistory));
        }

        public bool Evaluate(
            IReadOnlyList<NPCDialogueConditionDefinition> conditions,
            NPCDialogueRuntimeState npcState)
        {
            if (conditions == null || npcState == null)
            {
                return false;
            }

            for (int i = 0; i < conditions.Count; i++)
            {
                NPCDialogueConditionDefinition condition = conditions[i];

                if (condition == null)
                {
                    return false;
                }

                if (!EvaluateCondition(condition, npcState))
                {
                    return false;
                }
            }

            return true;
        }

        private bool EvaluateCondition(
            NPCDialogueConditionDefinition condition,
            NPCDialogueRuntimeState npcState)
        {
            bool result;

            switch (condition.Type)
            {
                case NPCDialogueConditionType.Quest:
                    result = EvaluateQuestCondition(condition);
                    break;

                case NPCDialogueConditionType.Dialogue:
                    result = EvaluateDialogueCondition(
                        condition,
                        npcState);
                    break;

                case NPCDialogueConditionType.GameplayEvent:
                    result = EvaluateGameplayEventCondition(condition);
                    break;

                default:
                    return false;
            }

            return condition.Invert ? !result : result;
        }

        private bool EvaluateQuestCondition(
            NPCDialogueConditionDefinition condition)
        {
            if (string.IsNullOrWhiteSpace(condition.QuestId))
            {
                return false;
            }

            if (!missionProgressionService.TryGetStatus(
                    condition.QuestId,
                    out QuestStatus currentStatus))
            {
                return false;
            }

            return currentStatus == condition.RequiredQuestStatus;
        }

        private static bool EvaluateDialogueCondition(
            NPCDialogueConditionDefinition condition,
            NPCDialogueRuntimeState npcState)
        {
            if (string.IsNullOrWhiteSpace(condition.DialogueId))
            {
                return false;
            }

            return npcState.IsDialogueCompleted(condition.DialogueId);
        }

        private bool EvaluateGameplayEventCondition(
            NPCDialogueConditionDefinition condition)
        {
            if (string.IsNullOrWhiteSpace(condition.EventType))
            {
                return false;
            }

            GameplayEventHistoryCursor cursor =
                gameplayEventHistory.CaptureCursor();

            IReadOnlyList<IGameplayEvent> events =
                gameplayEventHistory.GetEventsBefore(
                    condition.EventType,
                    cursor);

            return events.Count > 0;
        }
    }
}
