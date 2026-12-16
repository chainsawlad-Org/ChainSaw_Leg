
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
        private readonly ILanguageService languageService;

        public DialogueInputRouterInitializer(
            DialogueInputRouter dialogueInputRouter,
            IGameInputService inputService,
            IDialogueRunner dialogueRunner,
            DialogueUI_RPG dialogueUI,
            ILocalizationService localizationService,
            ILanguageService languageService)
        {
            this.dialogueInputRouter = dialogueInputRouter;
            this.inputService = inputService;
            this.dialogueRunner = dialogueRunner;
            this.dialogueUI = dialogueUI;
            this.localizationService = localizationService;
            this.languageService = languageService;
        }

        public void Initialize()
        {
            dialogueInputRouter.Initialize(
                inputService,
                dialogueRunner,
                dialogueUI,
                localizationService,
                languageService);
        }
    }
}
