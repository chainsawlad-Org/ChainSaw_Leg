
namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueSessionRequest
    {
        public string DialogueId { get; }
        public DialogueFormat Format { get; }
        public DialoguePriority Priority { get; }
        public InputBlockChannels BlockedInputChannels { get; }

        public DialogueSessionRequest(
            string dialogueId,
            DialogueFormat format,
            DialoguePriority priority,
            InputBlockChannels blockedInputChannels)
        {
            DialogueId = dialogueId;
            Format = format;
            Priority = priority;
            BlockedInputChannels = blockedInputChannels;
        }
    }
}
