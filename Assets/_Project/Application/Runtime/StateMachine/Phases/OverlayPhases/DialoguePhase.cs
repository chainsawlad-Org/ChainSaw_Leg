using System;
using ChainSawLeg.Features.Dialogue;
using Cysharp.Threading.Tasks;

namespace ChainSawLeg.Application
{
    public class DialoguePhase : OverlayPhase
    {
        private readonly IDialogueManager dialogueManager;
        private readonly GameStateMachine gameStateMachine;
        private readonly DialogueViewRegistry dialogueViewRegistry;
        private readonly DialogueInputRouterRegistry routerRegistry;

        private DialogueSession activeSession;

        private string dialogueId;
        private string npcId;

        private bool isActive;

        public override bool CanStack => false;

        public override InputBlockChannels BlockedInputChannels =>
            InputBlockChannels.None;

        public DialoguePhase(
            IDialogueManager dialogueManager,
            GameStateMachine gameStateMachine,
            DialogueViewRegistry dialogueViewRegistry,
            DialogueInputRouterRegistry routerRegistry)
        {
            this.dialogueManager = dialogueManager
                ?? throw new ArgumentNullException(nameof(dialogueManager));

            this.gameStateMachine = gameStateMachine
                ?? throw new ArgumentNullException(nameof(gameStateMachine));

            this.dialogueViewRegistry = dialogueViewRegistry
                ?? throw new ArgumentNullException(nameof(dialogueViewRegistry));

            this.routerRegistry = routerRegistry
                ?? throw new ArgumentNullException(nameof(routerRegistry));
        }

        public void Configure(string id)
        {
            Configure(id, null);
        }

        public void Configure(string id, string sourceNpcId)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException(
                    "Dialogue ID cannot be empty.",
                    nameof(id));
            }

            dialogueId = id;
            npcId = sourceNpcId;
        }

        public override UniTask Enter()
        {
            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                throw new InvalidOperationException(
                    "DialoguePhase was entered without a dialogue ID.");
            }

            if (isActive)
            {
                throw new InvalidOperationException(
                    "DialoguePhase is already active.");
            }

            isActive = true;

            dialogueManager.SessionEnded += OnSessionEnded;

            try
            {
                DialogueInputRouter inputRouter =
                    routerRegistry.GetRequired();

                DialogueStartResult result = dialogueManager.TryStart(
                    new DialogueSessionRequest(
                        dialogueId,
                        DialogueFormat.UI,
                        DialoguePriority.Story,
                        InputBlockChannels.None,
                        npcId));

                if (!result.Success)
                {
                    throw new InvalidOperationException(
                        $"Failed to start dialogue '{dialogueId}'. " +
                        $"Reason: {result.Failure}.");
                }

                activeSession = result.Session;

                inputRouter.BindRunner(activeSession.Runner);
            }
            catch
            {
                isActive = false;

                dialogueManager.SessionEnded -= OnSessionEnded;

                if (activeSession != null &&
                    activeSession.State != DialogueSessionState.Ended)
                {
                    dialogueManager.EndSession(
                        activeSession,
                        DialogueEndReason.Cancelled);
                }

                activeSession = null;

                throw;
            }

            return UniTask.CompletedTask;
        }

        public override UniTask Exit()
        {
            isActive = false;

            dialogueManager.SessionEnded -= OnSessionEnded;

            if (routerRegistry.HasRouter)
                routerRegistry.GetRequired().UnbindRunner();

            if (activeSession != null &&
                activeSession.State != DialogueSessionState.Ended)
            {
                dialogueManager.EndSession(
                    activeSession,
                    DialogueEndReason.Cancelled);
            }

            activeSession = null;
            dialogueId = null;
            npcId = null;

            return UniTask.CompletedTask;
        }

        private void OnSessionEnded(DialogueSession session)
        {
            if (!isActive)
                return;

            if (session != activeSession)
                return;

            ClosePhaseAsync().Forget();
        }

        private async UniTask ClosePhaseAsync()
        {
            if (!isActive)
                return;

            if (!gameStateMachine.IsTopOverlay<DialoguePhase>())
                return;

            await dialogueViewRegistry.Get().HideAnimatedAsync();

            if (!isActive)
                return;

            if (!gameStateMachine.IsTopOverlay<DialoguePhase>())
                return;

            await gameStateMachine.PopOverlay();
        }
    }
}