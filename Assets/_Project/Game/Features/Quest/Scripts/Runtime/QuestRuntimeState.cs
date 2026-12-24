
using System.Collections.Generic;

namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestRuntimeState
    {
        private readonly List<QuestStepRuntimeState> steps =
            new List<QuestStepRuntimeState>();

        public string QuestId { get; }

        public string CurrentStepId { get; private set; }

        public IReadOnlyList<QuestStepRuntimeState> Steps => steps;

        internal QuestRuntimeState(QuestDefinition definition)
        {
            QuestId = definition.Id;

            foreach (QuestStepDefinition step in definition.Steps)
            {
                steps.Add(new QuestStepRuntimeState(step));
            }
        }

        internal bool ActivateFirstStep()
        {
            if (steps.Count == 0)
                return false;

            return ActivateStep(0);
        }

        internal bool ActivateNextStep(string completedStepId)
        {
            int index = steps.FindIndex(
                step => step.StepId == completedStepId);

            if (index < 0)
                return false;

            int nextIndex = index + 1;

            if (nextIndex >= steps.Count)
            {
                CurrentStepId = null;
                return false;
            }

            return ActivateStep(nextIndex);
        }

        internal bool ActivateStep(int index)
        {
            if (index < 0 || index >= steps.Count)
                return false;

            QuestStepRuntimeState step = steps[index];

            if (!step.Activate())
                return false;

            CurrentStepId = step.StepId;
            return true;
        }

        internal QuestStepRuntimeState FindStep(string stepId)
        {
            return steps.Find(step => step.StepId == stepId);
        }

        internal bool AreAllStepsCompleted()
        {
            if (steps.Count == 0)
                return false;

            foreach (QuestStepRuntimeState step in steps)
            {
                if (step.Status != QuestStepStatus.Completed)
                    return false;
            }

            return true;
        }

        internal void SkipRemainingSteps()
        {
            foreach (QuestStepRuntimeState step in steps)
                step.Skip();

            CurrentStepId = null;
        }
    }
}
