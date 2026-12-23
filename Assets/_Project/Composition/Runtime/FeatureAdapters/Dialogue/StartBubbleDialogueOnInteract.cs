
using ChainSawLeg.Coordination.Runtime;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Composition;
using ChainSawLeg.Game.Shared;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Application
{
    public sealed class StartBubbleDialogueOnInteract : MonoBehaviour
    {
        [Header("Dialogue")]
        [SerializeField]
        private string dialogueId;

        [SerializeField]
        private DialoguePriority priority = DialoguePriority.Player;

        private IDialogueManager dialogueManager;
        private BackgroundDialogueController backgroundDialogueController;
        private BubbleDialoguePresenter bubbleDialoguePresenter;
        private DialogueBubbleInputRouterRegistry routerRegistry;

        [Inject]
        public void Construct(
            IDialogueManager dialogueManager,
            BackgroundDialogueController backgroundDialogueController,
            BubbleDialoguePresenter bubbleDialoguePresenter,
            DialogueBubbleInputRouterRegistry routerRegistry)
        {
            this.dialogueManager = dialogueManager;
            this.backgroundDialogueController = backgroundDialogueController;
            this.bubbleDialoguePresenter = bubbleDialoguePresenter;
            this.routerRegistry = routerRegistry;
        }

        public void StartDialogue()
        {
            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                Debug.LogError(
                    "[StartBubbleDialogueOnInteract] Dialogue ID is empty.",
                    this);

                return;
            }

            if (priority == DialoguePriority.Background)
            {
                StartBackgroundDialogue();
                return;
            }

            StartInteractiveDialogue();
        }

        private void StartBackgroundDialogue()
        {
            DialogueStartResult result =
                backgroundDialogueController.TryStart(dialogueId);

            if (!result.Success)
            {
                Debug.LogWarning(
                    "[StartBubbleDialogueOnInteract] Failed to start Background dialogue. " +
                    $"Reason: {result.Failure}.",
                    this);
            }
        }

        private void StartInteractiveDialogue()
        {
            InputBlockChannels blockedChannels =
                GetBlockedChannels(priority);

            DialogueStartResult result = dialogueManager.TryStart(
                new DialogueSessionRequest(
                    dialogueId,
                    DialogueFormat.Bubble,
                    priority,
                    blockedChannels));

            if (!result.Success)
            {
                Debug.LogWarning(
                    "[StartBubbleDialogueOnInteract] Failed to start dialogue. " +
                    $"Reason: {result.Failure}.",
                    this);

                return;
            }

            DialogueSession session = result.Session;

            if (!bubbleDialoguePresenter.TryBindSession(session))
            {
                Debug.LogError(
                    "[StartBubbleDialogueOnInteract] Failed to bind dialogue presentation.",
                    this);

                dialogueManager.EndSession(
                    session,
                    DialogueEndReason.Cancelled);

                return;
            }

            routerRegistry
                .GetRequired()
                .BindRunner(session.Runner);
        }

        private static InputBlockChannels GetBlockedChannels(
            DialoguePriority dialoguePriority)
        {
            switch (dialoguePriority)
            {
                case DialoguePriority.Player:
                    return InputBlockChannels.Interact;

                case DialoguePriority.Story:
                    return InputBlockChannels.Exploration;

                default:
                    return InputBlockChannels.None;
            }
        }
    }
}
