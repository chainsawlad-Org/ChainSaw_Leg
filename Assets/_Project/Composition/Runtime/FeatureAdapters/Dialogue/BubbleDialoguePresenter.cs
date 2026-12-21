
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;
using ChainSawLeg.UI;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class BubbleDialoguePresenter :
        MonoBehaviour,
        IBubbleDialogueTextProgress
    {
        [Header("References")]
        [SerializeField]
        private DialogueUI_Bubble bubblePrefab;

        private IDialogueSpeakerRegistry speakerRegistry;
        private ILocalizationService localizationService;
        private ILanguageService languageService;

        private DialogueSession currentSession;
        private DialogueUI_Bubble currentBubble;

        private bool isInitialized;
        private bool isSubscribed;

        public bool IsTyping =>
            currentBubble != null && currentBubble.IsTyping;

        public bool HasNextPage =>
            currentBubble != null && currentBubble.HasNextPage;

        [Inject]
        public void Construct(
            IDialogueSpeakerRegistry speakerRegistry,
            ILocalizationService localizationService,
            ILanguageService languageService)
        {
            this.speakerRegistry = speakerRegistry;
            this.localizationService = localizationService;
            this.languageService = languageService;

            isInitialized = true;

            SubscribeToLanguageChanges();
        }

        private void OnEnable()
        {
            SubscribeToLanguageChanges();
        }

        private void OnDisable()
        {
            UnsubscribeFromLanguageChanges();
            UnbindSession();
        }

        private void OnDestroy()
        {
            if (currentBubble != null)
            {
                Destroy(currentBubble.gameObject);
                currentBubble = null;
            }
        }

        public void BindSession(DialogueSession session)
        {
            if (!isInitialized)
            {
                Debug.LogError(
                    "[BubbleDialoguePresenter] Presenter is not initialized.",
                    this);
                return;
            }

            if (session == null)
            {
                Debug.LogError(
                    "[BubbleDialoguePresenter] Session is null.",
                    this);
                return;
            }

            if (session.Format != DialogueFormat.Bubble)
            {
                Debug.LogError(
                    "[BubbleDialoguePresenter] Cannot present a non-Bubble session.",
                    this);
                return;
            }

            if (currentSession == session)
                return;

            UnbindSession();

            currentSession = session;

            currentSession.Runner.NodeChanged += OnNodeChanged;
            currentSession.Runner.DialogueEnded += OnDialogueEnded;

            if (currentSession.Runner.CurrentNode != null)
            {
                ShowNode(currentSession.Runner.CurrentNode);
            }
        }

        public void UnbindSession()
        {
            if (currentSession != null)
            {
                currentSession.Runner.NodeChanged -= OnNodeChanged;
                currentSession.Runner.DialogueEnded -= OnDialogueEnded;
            }

            currentSession = null;

            HideBubble();
        }

        public void CompleteTyping()
        {
            if (currentBubble != null)
                currentBubble.CompleteTyping();
        }

        public void ShowNextPage()
        {
            if (currentBubble != null)
                currentBubble.ShowNextPage();
        }

        private void OnNodeChanged(DialogueNode node)
        {
            ShowNode(node);
        }

        private void ShowNode(DialogueNode node)
        {
            if (node == null)
            {
                HideBubble();
                return;
            }

            // Only displaying regular dialogue lines for now.
            if (node.Type != DialogueNodeType.Line)
            {
                HideBubble();
                return;
            }

            if (!speakerRegistry.TryGetSpeaker(
                node.SpeakerId,
                out Transform speaker))
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] Speaker '{node.SpeakerId}' was not found.",
                    this);

                HideBubble();
                return;
            }

            DialogueSpeaker dialogueSpeaker =
                speaker.GetComponent<DialogueSpeaker>();

            if (dialogueSpeaker == null)
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] DialogueSpeaker component not found on '{speaker.name}'.",
                    speaker);

                HideBubble();
                return;
            }

            Transform dialogueAnchor = dialogueSpeaker.DialogueAnchor;

            if (!localizationService.TryGetText(
                node.TextKey,
                out string localizedText))
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] Localization key '{node.TextKey}' was not found.",
                    this);

                HideBubble();
                return;
            }

            if (currentBubble == null)
            {
                if (bubblePrefab == null)
                {
                    Debug.LogError(
                        "[BubbleDialoguePresenter] Bubble prefab is not assigned.",
                        this);

                    return;
                }

                currentBubble =
                    Instantiate(bubblePrefab, dialogueAnchor, false);
            }

            currentBubble.SetTarget(dialogueAnchor);
            currentBubble.Show(localizedText);
        }

        private void OnLanguageChanged(string language)
        {
            if (currentSession == null)
                return;

            DialogueNode currentNode =
                currentSession.Runner.CurrentNode;

            if (currentNode != null)
                ShowNode(currentNode);
        }

        private void OnDialogueEnded(Dialogue dialogue)
        {
            UnbindSession();
        }

        private void HideBubble()
        {
            if (currentBubble == null)
                return;

            currentBubble.Hide();
        }

        private void SubscribeToLanguageChanges()
        {
            if (!isInitialized ||
                !isActiveAndEnabled ||
                isSubscribed)
            {
                return;
            }

            languageService.LanguageChanged += OnLanguageChanged;
            isSubscribed = true;
        }

        private void UnsubscribeFromLanguageChanges()
        {
            if (!isSubscribed)
                return;

            languageService.LanguageChanged -= OnLanguageChanged;
            isSubscribed = false;
        }
    }
}
