
namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueChoiceJsonEntry
    {
        public string choice_id { get; set; }
        public string dialogue_id { get; set; }
        public string node_id { get; set; }
        public string text_key { get; set; }
        public string next_node_id { get; set; }
        public string outcome_id { get; set; }
    }
}
