using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public interface IDialogueDatabase
    {
        // Dialogues
        Dialogue GetDialogue(string dialogueId);

        bool TryGetDialogue(
            string dialogueId,
            out Dialogue dialogue);

        bool Contains(string dialogueId);

        IReadOnlyCollection<Dialogue> GetAll();


        // Outcomes
        DialogueOutcome GetOutcome(string outcomeId);

        bool TryGetOutcome(
            string outcomeId,
            out DialogueOutcome outcome);

        bool ContainsOutcome(string outcomeId);

        IReadOnlyCollection<DialogueOutcome> GetAllOutcomes();
    }
}