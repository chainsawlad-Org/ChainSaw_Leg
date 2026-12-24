namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueSessionRequest
    {
        public string DialogueId { get; }
        public DialogueFormat Format { get; }
        public DialoguePriority Priority { get; }
        public InputBlockChannels BlockedInputChannels { get; }
        public string NPCId { get; }

        public DialogueSessionRequest(
            string dialogueId,
            DialogueFormat format,
            DialoguePriority priority,
            InputBlockChannels blockedInputChannels,
            string npcId = null)
        {
            DialogueId = dialogueId;
            Format = format;
            Priority = priority;
            BlockedInputChannels = blockedInputChannels;
            NPCId = npcId;
        }
    }
}