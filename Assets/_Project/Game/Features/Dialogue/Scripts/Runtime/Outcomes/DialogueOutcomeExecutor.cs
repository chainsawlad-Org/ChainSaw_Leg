using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueOutcomeExecutor : IDialogueOutcomeExecutor
    {
        public void Execute(DialogueOutcome outcome)
        {
            if (outcome == null)
            {
                if (outcome == null)
                {
                    Debug.LogWarning(
                        "[DialogueOutcomeExecutor] Received null outcome.");

                    return;
                }

                if (outcome.Actions == null || outcome.Actions.Count == 0)
                {
                    Debug.LogWarning(
                        $"[DialogueOutcomeExecutor] Outcome '{outcome.Id}' has no actions.");

                    return;
                }

                Debug.Log(
                    $"[DialogueOutcomeExecutor] Outcome '{outcome.Id}' " +
                    $"contains {outcome.Actions.Count} actions. " +
                    "Execution is not implemented yet.");
            }
        }
    }
}
