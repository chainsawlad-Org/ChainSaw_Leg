
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Composition;
using ChainSawLeg.Game.Shared;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Application
{
    public sealed class StartBubbleDialogueOnInteract : MonoBehaviour
    {
        [SerializeField]
        private string dialogueId;

        private IDialogueManager dialogueManager;
        private BubbleDialoguePresenter bubbleDialoguePresenter;
        private DialogueBubbleInputRouterRegistry routerRegistry;

        [Inject]
        public void Construct(
            IDialogueManager dialogueManager,
            BubbleDialoguePresenter bubbleDialoguePresenter,
            DialogueBubbleInputRouterRegistry routerRegistry)
        {
            this.dialogueManager = dialogueManager;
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

            DialogueStartResult result = dialogueManager.TryStart(
                new DialogueSessionRequest(
                    dialogueId,
                    DialogueFormat.Bubble,
                    DialoguePriority.Player,
                    InputBlockChannels.Interact));

            if (!result.Success)
            {
                Debug.LogWarning(
                    $"[StartBubbleDialogueOnInteract] Failed to start dialogue. " +
                    $"Reason: {result.Failure}.",
                    this);

                return;
            }

            bubbleDialoguePresenter.BindSession(result.Session);

            routerRegistry
                .GetRequired()
                .BindRunner(result.Session.Runner);
        }
    }
}
