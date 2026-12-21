using System;
using ChainSawLeg.Application;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;
using ChainSawLeg.Infrastructure;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class DialogueBubbleInputRouterInitializer : IInitializable, IDisposable
    {
        private readonly DialogueBubbleInputRouter dialogueBubbleInputRouter;
        private readonly DialogueBubbleInputRouterRegistry routerRegistry;
        private readonly IGameInputService inputService;
        private readonly BubbleDialoguePresenter bubbleDialoguePresenter;

        private bool isRegistered;

        public DialogueBubbleInputRouterInitializer(
            DialogueBubbleInputRouter dialogueBubbleInputRouter,
            DialogueBubbleInputRouterRegistry routerRegistry,
            IGameInputService inputService,
            BubbleDialoguePresenter bubbleDialoguePresenter)
        {
            this.dialogueBubbleInputRouter = dialogueBubbleInputRouter;
            this.routerRegistry = routerRegistry;
            this.inputService = inputService;
            this.bubbleDialoguePresenter = bubbleDialoguePresenter;
        }

        public void Initialize()
        {
            dialogueBubbleInputRouter.Initialize(
                inputService,
                bubbleDialoguePresenter);

            routerRegistry.Register(dialogueBubbleInputRouter);

            isRegistered = true;
        }

        public void Dispose()
        {
            if (!isRegistered)
                return;

            dialogueBubbleInputRouter.UnbindRunner();
            routerRegistry.Unregister(dialogueBubbleInputRouter);

            isRegistered = false;
        }
    }
}