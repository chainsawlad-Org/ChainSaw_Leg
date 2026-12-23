using System;
using System.Collections.Generic;


namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueNode
    {
        public string Id { get; }
        public DialogueNodeType Type { get; }
        public string SpeakerId { get; }
        public string TextKey { get; }

        public string NextNodeId { get; }

        public IReadOnlyList<DialogueChoice> Choices { get; }

        public DialogueNode(string id, DialogueNodeType type, string speakerId, string textKey, string nextNodeId, IReadOnlyList<DialogueChoice> choices)
        {
            Id = id;
            Type = type;
            SpeakerId = speakerId;
            TextKey = textKey;
            NextNodeId = nextNodeId;

            Choices = new List<DialogueChoice>(
                choices ?? throw new ArgumentNullException(nameof(choices)));
        }
    }
}
