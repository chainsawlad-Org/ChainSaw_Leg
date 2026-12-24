
namespace ChainSawLeg.Features.Quest
{
    public sealed class QuestObjectiveRuntimeState
    {
        public string ObjectiveId { get; }

        public QuestObjectiveStatus Status { get; private set; }

        public int CurrentCount { get; private set; }

        internal QuestObjectiveRuntimeState(string objectiveId)
        {
            ObjectiveId = objectiveId;
            Status = QuestObjectiveStatus.Locked;
            CurrentCount = 0;
        }

        internal bool Activate()
        {
            if (Status != QuestObjectiveStatus.Locked)
                return false;

            Status = QuestObjectiveStatus.Active;
            return true;
        }

        internal bool AddProgress(int amount, int requiredCount)
        {
            if (Status != QuestObjectiveStatus.Active)
                return false;

            if (amount <= 0 || requiredCount <= 0)
                return false;

            long newCount = (long)CurrentCount + amount;

            CurrentCount = (int)System.Math.Min(
                newCount,
                requiredCount);

            if (CurrentCount >= requiredCount)
                Status = QuestObjectiveStatus.Completed;

            return true;
        }

        internal bool Skip()
        {
            if (Status != QuestObjectiveStatus.Locked &&
                Status != QuestObjectiveStatus.Active)
                return false;

            Status = QuestObjectiveStatus.Skipped;
            return true;
        }
    }
}
