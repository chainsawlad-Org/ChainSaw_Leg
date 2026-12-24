
using System.Collections.Generic;

namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestStepRuntimeState
    {
        private readonly List<QuestObjectiveRuntimeState> objectives =
            new List<QuestObjectiveRuntimeState>();

        public string StepId { get; }

        public QuestStepStatus Status { get; private set; }

        public IReadOnlyList<QuestObjectiveRuntimeState> Objectives =>
            objectives;

        internal QuestStepRuntimeState(QuestStepDefinition definition)
        {
            StepId = definition.Id;
            Status = QuestStepStatus.Locked;

            foreach (QuestObjectiveDefinition objective in definition.Objectives)
            {
                objectives.Add(
                    new QuestObjectiveRuntimeState(objective.Id));
            }
        }

        internal bool Activate()
        {
            if (Status != QuestStepStatus.Locked)
                return false;

            Status = QuestStepStatus.Active;

            foreach (QuestObjectiveRuntimeState objective in objectives)
                objective.Activate();

            return true;
        }

        internal bool Complete()
        {
            if (Status != QuestStepStatus.Active)
                return false;

            Status = QuestStepStatus.Completed;
            return true;
        }

        internal bool Skip()
        {
            if (Status != QuestStepStatus.Locked &&
                Status != QuestStepStatus.Active)
                return false;

            foreach (QuestObjectiveRuntimeState objective in objectives)
                objective.Skip();

            Status = QuestStepStatus.Skipped;
            return true;
        }

        internal QuestObjectiveRuntimeState FindObjective(string objectiveId)
        {
            return objectives.Find(
                objective => objective.ObjectiveId == objectiveId);
        }

        internal void SkipRemainingObjectives()
        {
            foreach (QuestObjectiveRuntimeState objective in objectives)
                objective.Skip();
        }
    }
}
