using System;
using ChainSawLeg.Game.Shared;
using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueBubbleInputRouter : MonoBehaviour
    {
        private IGameInputService inputService;
        private IBubbleDialogueTextProgress bubbleTextProgress;
        private IDialogueRunner dialogueRunner;

        private bool isInitialized;
        private bool isRunnerSubscribed;

        public void Initialize(IGameInputService inputService, IBubbleDialogueTextProgress textProgress)
        {
            if (isInitialized)
                return;

            this.inputService = inputService
                ?? throw new ArgumentNullException(nameof(inputService));

            bubbleTextProgress = textProgress
                ?? throw new ArgumentNullException(nameof(textProgress));

            isInitialized = true;
        }

        public void BindRunner(IDialogueRunner runner)
        {
            if (!isInitialized)
                throw new InvalidOperationException(
                    "DialogueBubbleInputRouter is not initialized.");

            if (runner == null)
                throw new ArgumentNullException(nameof(runner));

            if (dialogueRunner == runner)
                return;

            UnsubscribeRunner();

            dialogueRunner = runner;

            inputService.ConsumeSubmit();

            if (isActiveAndEnabled)
                SubscribeRunner();
        }

        public void UnbindRunner()
        {
            UnsubscribeRunner();
            dialogueRunner = null;
        }

        private void OnEnable()
        {
            SubscribeRunner();
        }

        private void OnDisable()
        {
            UnsubscribeRunner();
        }

        private void SubscribeRunner()
        {
            if (dialogueRunner == null ||
                !isActiveAndEnabled ||
                isRunnerSubscribed)
            {
                return;
            }

            dialogueRunner.DialogueEnded += OnDialogueEnded;
            isRunnerSubscribed = true;
        }

        private void UnsubscribeRunner()
        {
            if (!isRunnerSubscribed || dialogueRunner == null)
                return;

            dialogueRunner.DialogueEnded -= OnDialogueEnded;
            isRunnerSubscribed = false;
        }

        private void Update()
        {
            if (!isInitialized || dialogueRunner == null)
                return;

            if (!inputService.IsReady)
                return;

            if (dialogueRunner.State != DialogueRuntimeState.AwaitingInput)
                return;

            HandleConfirmation();
        }



        private void HandleConfirmation()
        {
            if (!inputService.UiSubmitPressed)
                return;

            inputService.ConsumeSubmit();

            if (bubbleTextProgress.IsTyping)
            {
                bubbleTextProgress.CompleteTyping();
                return;
            }

            if (bubbleTextProgress.HasNextPage)
            {
                bubbleTextProgress.ShowNextPage();
                return;
            }

            dialogueRunner.Continue();
        }



        private void OnDialogueEnded(Dialogue dialogue)
        {
            UnbindRunner();
        }
    }
}