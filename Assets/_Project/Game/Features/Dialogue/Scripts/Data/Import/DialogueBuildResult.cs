
using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueBuildResult
    {
        public IReadOnlyList<Dialogue> Dialogues { get; }
        public IReadOnlyDictionary<string, DialogueOutcome> Outcomes { get; }

        public DialogueBuildResult(
            IReadOnlyList<Dialogue> dialogues,
            IReadOnlyDictionary<string, DialogueOutcome> outcomes)
        {
            Dialogues = dialogues;
            Outcomes = outcomes;
        }
    }
}