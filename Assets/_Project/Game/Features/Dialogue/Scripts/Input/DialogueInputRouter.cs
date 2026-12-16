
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
        private bool isSubscribed;

        public void Initialize(
            IGameInputService inputService,
            IDialogueRunner dialogueRunner,
            DialogueUI_RPG dialogueUI,
            ILocalizationService localizationService,
            ILanguageService languageService)
        {
            if (isInitialized)
                return;

            this.inputService = inputService;
            this.dialogueRunner = dialogueRunner;
            this.dialogueUI = dialogueUI;
            this.localizationService = localizationService;
            this.languageService = languageService;

            isInitialized = true;

            Subscribe();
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
            if (!isInitialized || !isActiveAndEnabled || isSubscribed)
                return;

            dialogueRunner.NodeChanged += OnNodeChanged;
            dialogueRunner.DialogueEnded += OnDialogueEnded;
            dialogueRunner.DialogueStarted += OnDialogueStarted;

            languageService.LanguageChanged += OnLanguageChanged;

            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
                return;

            dialogueRunner.NodeChanged -= OnNodeChanged;
            dialogueRunner.DialogueEnded -= OnDialogueEnded;
            dialogueRunner.DialogueStarted -= OnDialogueStarted;

            languageService.LanguageChanged -= OnLanguageChanged;

            isSubscribed = false;
        }

        private void Update()
        {
            if (!isInitialized)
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
            dialogueUI.Hide();
        }

        private void OnLanguageChanged(string language)
        {
            if (currentNode == null)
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
