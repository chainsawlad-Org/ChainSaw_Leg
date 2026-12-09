
namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueChoice
    {
        public string Id { get; }
        public string TextKey { get; }
        public string NextNodeId { get; }
        public string OutcomeId { get; set; }

        public DialogueChoice(string id, string textKey, string nextNodeId, string outcomeId)
        {
            Id = id;
            TextKey = textKey;
            NextNodeId = nextNodeId;
            OutcomeId = outcomeId;
        }
    }
}
