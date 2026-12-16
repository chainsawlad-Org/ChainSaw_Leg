
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class DialogueInputRouterInitializer : IInitializable
    {
        private readonly DialogueInputRouter dialogueInputRouter;
        private readonly IGameInputService inputService;
        private readonly IDialogueRunner dialogueRunner;
        private readonly DialogueUI_RPG dialogueUI;
        private readonly ILocalizationService localizationService;

        public DialogueInputRouterInitializer(
            DialogueInputRouter dialogueInputRouter,
            IGameInputService inputService,
            IDialogueRunner dialogueRunner,
            DialogueUI_RPG dialogueUI,
            ILocalizationService localizationService)
        {
            this.dialogueInputRouter = dialogueInputRouter;
            this.inputService = inputService;
            this.dialogueRunner = dialogueRunner;
            this.dialogueUI = dialogueUI;
            this.localizationService = localizationService;
        }

        public void Initialize()
        {
            dialogueInputRouter.Initialize(
                inputService,
                dialogueRunner,
                dialogueUI,
                localizationService);
        }
    }
}
