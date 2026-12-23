using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;
using ChainSawLeg.UI;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class BubbleDialoguePresenter : MonoBehaviour,
        IBubbleDialogueTextProgress,
        IBackgroundDialoguePresenter
    {
        [Header("References")]
        [SerializeField]
        private DialogueUI_Bubble bubblePrefab;

        private sealed class SessionPresentation
        {
            public DialogueSession Session { get; }

            public DialogueUI_Bubble Bubble { get; set; }

            public bool IsReady { get; set; }

            public Action<DialogueNode> NodeChangedHandler { get; set; }

            public Action<Dialogue> DialogueEndedHandler { get; set; }

            public SessionPresentation(DialogueSession session)
            {
                Session = session;
            }
        }

        private readonly Dictionary<DialogueSession, SessionPresentation>
            presentations = new();

        private IDialogueSpeakerRegistry speakerRegistry;
        private ILocalizationService localizationService;
        private ILanguageService languageService;

        private DialogueSession interactiveSession;

        private bool isInitialized;
        private bool isSubscribed;

        public bool IsTyping =>
            TryGetInteractivePresentation(
                out SessionPresentation presentation) &&
            presentation.IsReady &&
            presentation.Bubble != null &&
            presentation.Bubble.IsTyping;

        public bool HasNextPage =>
            TryGetInteractivePresentation(
                out SessionPresentation presentation) &&
            presentation.IsReady &&
            presentation.Bubble != null &&
            presentation.Bubble.HasNextPage;

        public int ActiveSessionCount => presentations.Count;

        [Inject]
        public void Construct(
            IDialogueSpeakerRegistry speakerRegistry,
            ILocalizationService localizationService,
            ILanguageService languageService)
        {
            this.speakerRegistry = speakerRegistry
                ?? throw new ArgumentNullException(nameof(speakerRegistry));

            this.localizationService = localizationService
                ?? throw new ArgumentNullException(nameof(localizationService));

            this.languageService = languageService
                ?? throw new ArgumentNullException(nameof(languageService));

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
        }

        private void OnDestroy()
        {
            UnbindAllSessions();
        }

        // --------------------------------------------------
        // Session management
        // --------------------------------------------------

        public bool TryBindSession(DialogueSession session)
        {
            if (!isInitialized)
            {
                Debug.LogError(
                    "[BubbleDialoguePresenter] Presenter is not initialized.",
                    this);

                return false;
            }

            if (session == null)
            {
                Debug.LogError(
                    "[BubbleDialoguePresenter] Session is null.",
                    this);

                return false;
            }

            if (session.Format != DialogueFormat.Bubble)
            {
                Debug.LogError(
                    "[BubbleDialoguePresenter] Cannot present a non-Bubble session.",
                    this);

                return false;
            }

            if (presentations.TryGetValue(
                    session,
                    out SessionPresentation existingPresentation))
            {
                return existingPresentation.IsReady;
            }

            SessionPresentation presentation =
                new SessionPresentation(session);

            presentation.NodeChangedHandler = node =>
                OnNodeChanged(presentation, node);

            presentation.DialogueEndedHandler = dialogue =>
                OnDialogueEnded(session);

            presentations.Add(session, presentation);

            session.Runner.NodeChanged +=
                presentation.NodeChangedHandler;

            session.Runner.DialogueEnded +=
                presentation.DialogueEndedHandler;

            if (session.Priority != DialoguePriority.Background)
            {
                if (interactiveSession != null &&
                    interactiveSession != session)
                {
                    Debug.LogError(
                        "[BubbleDialoguePresenter] Another interactive session is already bound.",
                        this);

                    UnbindSession(session);

                    return false;
                }

                interactiveSession = session;
            }

            if (session.Runner.CurrentNode == null)
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] Session '{session.Id}' has no current node.",
                    this);

                UnbindSession(session);

                return false;
            }

            presentation.IsReady = ShowNode(
                presentation,
                session.Runner.CurrentNode);

            RefreshBackgroundDimming();

            return presentation.IsReady;
        }

        // Compatibility method for existing interactive consumers.
        public void BindSession(DialogueSession session)
        {
            TryBindSession(session);
        }

        public void UnbindSession(DialogueSession session)
        {
            if (session == null)
                return;

            if (!presentations.TryGetValue(
                    session,
                    out SessionPresentation presentation))
            {
                return;
            }

            session.Runner.NodeChanged -=
                presentation.NodeChangedHandler;

            session.Runner.DialogueEnded -=
                presentation.DialogueEndedHandler;

            if (interactiveSession == session)
                interactiveSession = null;

            if (presentation.Bubble != null)
            {
                Destroy(presentation.Bubble.gameObject);
                presentation.Bubble = null;
            }

            presentations.Remove(session);

            RefreshBackgroundDimming();
        }

        public void UnbindSession()
        {
            if (interactiveSession != null)
                UnbindSession(interactiveSession);
        }

        private void UnbindAllSessions()
        {
            if (presentations.Count == 0)
            {
                interactiveSession = null;
                return;
            }

            List<DialogueSession> sessions =
                new List<DialogueSession>(presentations.Keys);

            foreach (DialogueSession session in sessions)
                UnbindSession(session);

            interactiveSession = null;
        }

        // --------------------------------------------------
        // Background dimming
        // --------------------------------------------------

        private bool HasActivePlayerSession()
        {
            foreach (SessionPresentation presentation in presentations.Values)
            {
                if (presentation.Session.Priority ==
                    DialoguePriority.Player)
                {
                    return true;
                }
            }

            return false;
        }

        private void RefreshBackgroundDimming()
        {
            bool shouldDimBackground =
                HasActivePlayerSession();

            foreach (SessionPresentation presentation in presentations.Values)
            {
                if (presentation.Session.Priority !=
                    DialoguePriority.Background)
                {
                    continue;
                }

                if (presentation.Bubble == null)
                    continue;

                presentation.Bubble.SetDimmed(
                    shouldDimBackground);
            }
        }

        // --------------------------------------------------
        // Presentation readiness
        // --------------------------------------------------

        public bool IsPresentationReady(DialogueSession session)
        {
            return TryGetPresentation(
                       session,
                       out SessionPresentation presentation) &&
                   presentation.IsReady &&
                   presentation.Bubble != null &&
                   presentation.Bubble.isActiveAndEnabled;
        }

        // --------------------------------------------------
        // Interactive session progress
        // --------------------------------------------------

        public void CompleteTyping()
        {
            if (TryGetInteractivePresentation(
                    out SessionPresentation presentation))
            {
                CompleteTyping(presentation.Session);
            }
        }

        public void ShowNextPage()
        {
            if (TryGetInteractivePresentation(
                    out SessionPresentation presentation))
            {
                ShowNextPage(presentation.Session);
            }
        }

        private bool TryGetInteractivePresentation(
            out SessionPresentation presentation)
        {
            presentation = null;

            if (interactiveSession == null)
                return false;

            return presentations.TryGetValue(
                interactiveSession,
                out presentation);
        }

        // --------------------------------------------------
        // Background session progress
        // --------------------------------------------------

        bool IBackgroundDialoguePresenter.IsTyping(
            DialogueSession session)
        {
            return IsPresentationReady(session) &&
                   TryGetPresentation(
                       session,
                       out SessionPresentation presentation) &&
                   presentation.Bubble.IsTyping;
        }

        bool IBackgroundDialoguePresenter.HasNextPage(
            DialogueSession session)
        {
            return IsPresentationReady(session) &&
                   TryGetPresentation(
                       session,
                       out SessionPresentation presentation) &&
                   presentation.Bubble.HasNextPage;
        }

        public void CompleteTyping(DialogueSession session)
        {
            if (!IsPresentationReady(session))
                return;

            if (TryGetPresentation(
                    session,
                    out SessionPresentation presentation))
            {
                presentation.Bubble.CompleteTyping();
            }
        }

        public void ShowNextPage(DialogueSession session)
        {
            if (!IsPresentationReady(session))
                return;

            if (TryGetPresentation(
                    session,
                    out SessionPresentation presentation))
            {
                presentation.Bubble.ShowNextPage();
            }
        }

        private bool TryGetPresentation(
            DialogueSession session,
            out SessionPresentation presentation)
        {
            presentation = null;

            if (session == null)
                return false;

            return presentations.TryGetValue(
                session,
                out presentation);
        }

        // --------------------------------------------------
        // Dialogue events
        // --------------------------------------------------

        private void OnNodeChanged(
            SessionPresentation presentation,
            DialogueNode node)
        {
            if (!presentations.ContainsKey(presentation.Session))
                return;

            presentation.IsReady = ShowNode(
                presentation,
                node);
        }

        private void OnDialogueEnded(DialogueSession session)
        {
            UnbindSession(session);
        }

        // --------------------------------------------------
        // Presentation
        // --------------------------------------------------

        private bool ShowNode(
            SessionPresentation presentation,
            DialogueNode node)
        {
            if (node == null)
            {
                HideBubble(presentation);
                return false;
            }

            if (node.Type != DialogueNodeType.Line)
            {
                HideBubble(presentation);
                return false;
            }

            if (!speakerRegistry.TryGetSpeaker(
                    node.SpeakerId,
                    out Transform speaker))
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] Speaker '{node.SpeakerId}' was not found.",
                    this);

                HideBubble(presentation);
                return false;
            }

            DialogueSpeaker dialogueSpeaker =
                speaker.GetComponent<DialogueSpeaker>();

            if (dialogueSpeaker == null)
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] DialogueSpeaker component not found on '{speaker.name}'.",
                    speaker);

                HideBubble(presentation);
                return false;
            }

            Transform dialogueAnchor =
                dialogueSpeaker.DialogueAnchor;

            if (dialogueAnchor == null)
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] DialogueAnchor is missing on '{speaker.name}'.",
                    speaker);

                HideBubble(presentation);
                return false;
            }

            if (!localizationService.TryGetText(
                    node.TextKey,
                    out string localizedText))
            {
                Debug.LogError(
                    $"[BubbleDialoguePresenter] Localization key '{node.TextKey}' was not found.",
                    this);

                HideBubble(presentation);
                return false;
            }

            if (presentation.Bubble == null)
            {
                if (bubblePrefab == null)
                {
                    Debug.LogError(
                        "[BubbleDialoguePresenter] Bubble prefab is not assigned.",
                        this);

                    return false;
                }

                presentation.Bubble =
                    Instantiate(
                        bubblePrefab,
                        dialogueAnchor,
                        false);
            }

            if (presentation.Bubble == null ||
                !presentation.Bubble.isActiveAndEnabled)
            {
                Debug.LogError(
                    "[BubbleDialoguePresenter] Bubble instance is not active.",
                    this);

                return false;
            }

            presentation.Bubble.SetTarget(dialogueAnchor);

            bool shouldDim =
                presentation.Session.Priority ==
                DialoguePriority.Background &&
                HasActivePlayerSession();

            presentation.Bubble.SetDimmed(shouldDim);

            presentation.Bubble.Show(localizedText);

            return true;
        }

        private void HideBubble(SessionPresentation presentation)
        {
            presentation.IsReady = false;

            if (presentation.Bubble != null)
                presentation.Bubble.Hide();
        }

        // --------------------------------------------------
        // Localization
        // --------------------------------------------------

        private void OnLanguageChanged(string language)
        {
            if (!isInitialized)
                return;

            foreach (SessionPresentation presentation in presentations.Values)
            {
                DialogueNode currentNode =
                    presentation.Session.Runner.CurrentNode;

                if (currentNode != null)
                {
                    presentation.IsReady = ShowNode(
                        presentation,
                        currentNode);
                }
            }

            RefreshBackgroundDimming();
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