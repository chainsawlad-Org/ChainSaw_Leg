namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueRunnerFactory : IDialogueRunnerFactory
    {
        private readonly IDialogueDatabase dialogueDatabase;
        private readonly IDialogueOutcomeExecutor outcomeExecutor;

        public DialogueRunnerFactory(
            IDialogueDatabase dialogueDatabase,
            IDialogueOutcomeExecutor outcomeExecutor)
        {
            this.dialogueDatabase = dialogueDatabase;
            this.outcomeExecutor = outcomeExecutor;
        }

        public IDialogueRunner Create()
        {
            return new DialogueRunner(
                dialogueDatabase,
                outcomeExecutor);
        }
    }
}