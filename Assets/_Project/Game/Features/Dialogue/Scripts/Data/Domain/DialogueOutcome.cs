
namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueOutcome
    {
        public string Id { get; }
        public string ActionType { get; }
        public string TargetId { get; }

        public DialogueOutcome(
            string id,
            string actionType,
            string targetId)
        {
            Id = id;
            ActionType = actionType;
            TargetId = targetId;
        }
    }
}