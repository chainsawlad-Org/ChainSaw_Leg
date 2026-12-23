
using System;
using System.Collections.Generic;
using ChainSawLeg.Game.Shared;
using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueInputRouter : MonoBehaviour
    {
        private IGameInputService inputService;
        private IDialogueRunner dialogueRunner;
        private DialogueUI_RPG dialogueUI;
        private ILocalizationService localizationService;
        private ILanguageService languageService;

        private DialogueNode currentNode;

        private bool isInitialized;
        private bool isRunnerSubscribed;
        private bool isLanguageSubscribed;

        public void Initialize(
            IGameInputService inputService,
            DialogueUI_RPG dialogueUI,
            ILocalizationService localizationService,
            ILanguageService languageService)
        {
            if (isInitialized)
                return;

            this.inputService = inputService
                ?? throw new ArgumentNullException(nameof(inputService));

            this.dialogueUI = dialogueUI
                ?? throw new ArgumentNullException(nameof(dialogueUI));

            this.localizationService = localizationService
                ?? throw new ArgumentNullException(nameof(localizationService));

            this.languageService = languageService
                ?? throw new ArgumentNullException(nameof(languageService));

            isInitialized = true;

            Subscribe();
        }

        public void BindRunner(IDialogueRunner runner)
        {
            if (!isInitialized)
            {
                throw new InvalidOperationException(
                    "DialogueInputRouter must be initialized before binding a runner.");
            }

            if (runner == null)
                throw new ArgumentNullException(nameof(runner));

            if (dialogueRunner == runner)
                return;

            UnsubscribeRunner();

            dialogueRunner = runner;

            if (isActiveAndEnabled)
                SubscribeRunner();

            SynchronizeWithRunner();
        }

        public void UnbindRunner()
        {
            UnsubscribeRunner();

            dialogueRunner = null;
            currentNode = null;
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!isInitialized || !isActiveAndEnabled)
                return;

            if (!isLanguageSubscribed)
            {
                languageService.LanguageChanged += OnLanguageChanged;
                isLanguageSubscribed = true;
            }

            if (dialogueRunner != null)
            {
                SubscribeRunner();
                SynchronizeWithRunner();
            }
        }

        private void Unsubscribe()
        {
            UnsubscribeRunner();

            if (isLanguageSubscribed)
            {
                languageService.LanguageChanged -= OnLanguageChanged;
                isLanguageSubscribed = false;
            }
        }

        private void SubscribeRunner()
        {
            if (dialogueRunner == null ||
                !isActiveAndEnabled ||
                isRunnerSubscribed)
            {
                return;
            }

            dialogueRunner.NodeChanged += OnNodeChanged;
            dialogueRunner.DialogueEnded += OnDialogueEnded;
            dialogueRunner.DialogueStarted += OnDialogueStarted;

            isRunnerSubscribed = true;
        }

        private void UnsubscribeRunner()
        {
            if (!isRunnerSubscribed || dialogueRunner == null)
                return;

            dialogueRunner.NodeChanged -= OnNodeChanged;
            dialogueRunner.DialogueEnded -= OnDialogueEnded;
            dialogueRunner.DialogueStarted -= OnDialogueStarted;

            isRunnerSubscribed = false;
        }

        private void SynchronizeWithRunner()
        {
            if (dialogueRunner == null)
                return;

            Dialogue dialogue = dialogueRunner.CurrentDialogue;

            if (dialogue == null)
                return;

            dialogueUI.BeginDialogue(dialogue);

            currentNode = dialogueRunner.CurrentNode;

            if (currentNode != null)
                DisplayCurrentNode();
        }

        private void Update()
        {
            if (!isInitialized || dialogueRunner == null)
                return;

            switch (dialogueRunner.State)
            {
                case DialogueRuntimeState.AwaitingInput:
                    HandleConfirmation();
                    break;

                case DialogueRuntimeState.AwaitingChoice:
                    HandleChoiceNavigation();
                    HandleConfirmation();
                    break;
            }
        }

        private void HandleChoiceNavigation()
        {
            if (inputService.PreviousPressed)
            {
                inputService.ConsumePrevious();
                dialogueUI.SelectPreviousChoice();
            }

            if (inputService.NextPressed)
            {
                inputService.ConsumeNext();
                dialogueUI.SelectNextChoice();
            }
        }

        private void HandleConfirmation()
        {
            if (!inputService.UiSubmitPressed)
                return;

            inputService.ConsumeSubmit();

            if (dialogueUI.IsTyping)
            {
                dialogueUI.CompleteTyping();
                return;
            }

            if (dialogueUI.IsAnimatingBlocks)
                return;

            switch (dialogueRunner.State)
            {
                case DialogueRuntimeState.AwaitingInput:
                    dialogueRunner.Continue();
                    break;

                case DialogueRuntimeState.AwaitingChoice:
                    if (dialogueUI.TryGetSelectedChoiceId(
                            out string choiceId))
                    {
                        dialogueRunner.SelectChoice(choiceId);
                    }

                    break;
            }
        }

        private void OnDialogueStarted(Dialogue dialogue)
        {
            currentNode = null;
            dialogueUI.BeginDialogue(dialogue);
        }

        private void OnNodeChanged(DialogueNode node)
        {
            currentNode = node;
            DisplayCurrentNode();
        }

        private void OnDialogueEnded(Dialogue dialogue)
        {
            currentNode = null;

            // Не вызываем dialogueUI.Hide() здесь.
            // Закрытием UI и его анимацией теперь управляет DialoguePhase.
        }

        private void OnLanguageChanged(string language)
        {
            if (currentNode == null || dialogueRunner == null)
                return;

            if (dialogueRunner.State != DialogueRuntimeState.AwaitingInput &&
                dialogueRunner.State != DialogueRuntimeState.AwaitingChoice)
            {
                return;
            }

            DisplayCurrentNode(isRefresh: true);
        }

        private void DisplayCurrentNode(bool isRefresh = false)
        {
            if (currentNode == null)
                return;

            string localizedText = ResolveText(currentNode.TextKey);

            List<string> localizedChoices = null;

            if (currentNode.Type == DialogueNodeType.Choice)
            {
                localizedChoices = new List<string>(
                    currentNode.Choices.Count);

                foreach (DialogueChoice choice in currentNode.Choices)
                {
                    localizedChoices.Add(
                        ResolveText(choice.TextKey));
                }
            }

            if (isRefresh)
            {
                dialogueUI.RefreshCurrentNode(
                    localizedText,
                    localizedChoices);
            }
            else
            {
                dialogueUI.ShowNode(
                    currentNode,
                    localizedText,
                    localizedChoices);
            }
        }

        private string ResolveText(string key)
        {
            if (localizationService.TryGetText(
                    key,
                    out string localizedText))
            {
                return localizedText;
            }

            Debug.LogError(
                "[DialogueInputRouter] Translation not found. " +
                $"Key: '{key}', " +
                $"Language: '{languageService.CurrentLanguage}'.");

            return $"[{key}]";
        }
    }
}
