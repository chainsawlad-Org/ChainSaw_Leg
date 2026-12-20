
using System;
using ChainSawLeg.Application;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class DialogueInputRouterInitializer : IInitializable, IDisposable
    {
        private readonly DialogueInputRouter dialogueInputRouter;
        private readonly DialogueInputRouterRegistry routerRegistry;
        private readonly IGameInputService inputService;
        private readonly DialogueUI_RPG dialogueUI;
        private readonly ILocalizationService localizationService;
        private readonly ILanguageService languageService;

        private bool isRegistered;

        public DialogueInputRouterInitializer(
            DialogueInputRouter dialogueInputRouter,
            DialogueInputRouterRegistry routerRegistry,
            IGameInputService inputService,
            DialogueUI_RPG dialogueUI,
            ILocalizationService localizationService,
            ILanguageService languageService)
        {
            this.dialogueInputRouter = dialogueInputRouter
                ?? throw new ArgumentNullException(nameof(dialogueInputRouter));

            this.routerRegistry = routerRegistry
                ?? throw new ArgumentNullException(nameof(routerRegistry));

            this.inputService = inputService
                ?? throw new ArgumentNullException(nameof(inputService));

            this.dialogueUI = dialogueUI
                ?? throw new ArgumentNullException(nameof(dialogueUI));

            this.localizationService = localizationService
                ?? throw new ArgumentNullException(nameof(localizationService));

            this.languageService = languageService
                ?? throw new ArgumentNullException(nameof(languageService));
        }

        public void Initialize()
        {
            dialogueInputRouter.Initialize(
                inputService,
                dialogueUI,
                localizationService,
                languageService);

            routerRegistry.Register(dialogueInputRouter);

            isRegistered = true;
        }

        public void Dispose()
        {
            if (!isRegistered)
                return;

            routerRegistry.Unregister(dialogueInputRouter);

            isRegistered = false;
        }
    }
}
