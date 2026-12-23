using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueOutcome
    {
        public string Id { get; }
        public IReadOnlyList<DialogueOutcomeAction> Actions { get; }

        public DialogueOutcome(string id, IReadOnlyList<DialogueOutcomeAction> actions)
        {
            Id = id;
            Actions = actions;
        }
    }
}