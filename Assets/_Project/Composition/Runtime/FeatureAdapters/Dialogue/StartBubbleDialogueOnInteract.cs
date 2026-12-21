using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Composition;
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

        [Inject]
        public void Construct(
            IDialogueManager dialogueManager,
            BubbleDialoguePresenter bubbleDialoguePresenter)
        {
            this.dialogueManager = dialogueManager;
            this.bubbleDialoguePresenter = bubbleDialoguePresenter;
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
                    DialoguePriority.Player));

            if (!result.Success)
            {
                Debug.LogWarning(
                    $"[StartBubbleDialogueOnInteract] Failed to start dialogue. " +
                    $"Reason: {result.Failure}.",
                    this);

                return;
            }

            bubbleDialoguePresenter.BindSession(result.Session);
        }
    }
}