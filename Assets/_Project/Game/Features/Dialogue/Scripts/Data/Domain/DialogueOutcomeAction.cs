
namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueOutcomeAction
    {
        public string ActionType { get; }
        public string TargetId { get; }

        public DialogueOutcomeAction(string actionType, string targetId)
        {
            ActionType = actionType;
            TargetId = targetId;
        }
    }
}