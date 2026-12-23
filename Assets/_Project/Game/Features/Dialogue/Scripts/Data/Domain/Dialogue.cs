using System;
using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class Dialogue
    {
        public IReadOnlyDictionary<string, DialogueNode> Nodes { get; }

        public string Id { get; }
        public string Title { get; }
        public string StartNodeId { get; }

        public Dialogue(string id, string title, string startNodeId, IReadOnlyDictionary<string, DialogueNode> nodes)
        {
            Id = id;
            Title = title;
            StartNodeId = startNodeId;

            Nodes = new Dictionary<string, DialogueNode>(
                nodes ?? throw new ArgumentNullException(nameof(nodes)));

        }

        public bool TryGetNode(string nodeId, out DialogueNode node)
        {
            return Nodes.TryGetValue(nodeId, out node);
        }
    }
}