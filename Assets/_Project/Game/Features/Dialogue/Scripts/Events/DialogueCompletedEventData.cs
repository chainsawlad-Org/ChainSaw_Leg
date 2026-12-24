using System;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueCompletedEventData
    {
        public string DialogueId { get; }
        public string NPCId { get; }
        public Guid SessionId { get; }

        public DialogueCompletedEventData(
            string dialogueId,
            string npcId,
            Guid sessionId)
        {
            DialogueId = dialogueId
                ?? throw new ArgumentNullException(nameof(dialogueId));

            SessionId = sessionId;
            NPCId = npcId;
        }
    }
}