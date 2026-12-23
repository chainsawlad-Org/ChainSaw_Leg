
using ChainSawLeg.Coordination.Runtime;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Composition;
using ChainSawLeg.Game.Shared;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Application
{
    [DefaultExecutionOrder(100)]
    public sealed class StartBubbleDialogueOnInteract : MonoBehaviour
    {
        [Header("Dialogue")]
        [SerializeField]
        private string dialogueId;

        [SerializeField]
        private DialoguePriority priority = DialoguePriority.Player;

        [Header("Player Dialogue Zone")]
        [SerializeField]
        private Transform zoneAnchor;

        [SerializeField, Min(0.1f)]
        private float zoneRadius = 2.5f;

        [Header("Dialogue Zone Magnet")]
        [SerializeField, Range(0f, 0.95f)]
        private float baseResistance = 0.15f;

        [SerializeField, Range(0f, 0.99f)]
        private float edgeResistance = 0.85f;

        private IDialogueManager dialogueManager;
        private BackgroundDialogueController backgroundDialogueController;
        private BubbleDialoguePresenter bubbleDialoguePresenter;
        private DialogueBubbleInputRouterRegistry routerRegistry;
        private PlayerMovement playerMovement;

        private DialogueSession activePlayerSession;

        [Inject]
        public void Construct(
            IDialogueManager dialogueManager,
            BackgroundDialogueController backgroundDialogueController,
            BubbleDialoguePresenter bubbleDialoguePresenter,
            DialogueBubbleInputRouterRegistry routerRegistry,
            PlayerMovement playerMovement)
        {
            this.dialogueManager = dialogueManager;
            this.backgroundDialogueController = backgroundDialogueController;
            this.bubbleDialoguePresenter = bubbleDialoguePresenter;
            this.routerRegistry = routerRegistry;
            this.playerMovement = playerMovement;

            dialogueManager.SessionEnded += OnSessionEnded;
        }

        private void Update()
        {
            if (activePlayerSession == null)
                return;

            if (zoneAnchor == null || playerMovement == null)
                return;

            Vector2 playerPosition = playerMovement.transform.position;
            Vector2 anchorPosition = zoneAnchor.position;

            float distance = Vector2.Distance(
                playerPosition,
                anchorPosition);

            if (distance > zoneRadius)
            {
                dialogueManager.EndSession(
                    activePlayerSession,
                    DialogueEndReason.Interrupted);
            }
        }

        private void FixedUpdate()
        {
            if (activePlayerSession == null)
                return;

            if (zoneAnchor == null || playerMovement == null)
                return;

            playerMovement.ApplyDialogueMagnet(
                zoneAnchor.position,
                zoneRadius,
                baseResistance,
                edgeResistance);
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

            if (priority == DialoguePriority.Player &&
                !ValidatePlayerDialogueZone())
            {
                return;
            }

            StartInteractiveDialogue();
        }

        private bool ValidatePlayerDialogueZone()
        {
            if (zoneAnchor == null)
            {
                Debug.LogError(
                    "[StartBubbleDialogueOnInteract] Player Dialogue Zone Anchor is not assigned.",
                    this);

                return false;
            }

            if (playerMovement == null)
            {
                Debug.LogError(
                    "[StartBubbleDialogueOnInteract] PlayerMovement is not injected.",
                    this);

                return false;
            }

            if (zoneRadius <= 0f)
            {
                Debug.LogError(
                    "[StartBubbleDialogueOnInteract] Zone radius must be greater than zero.",
                    this);

                return false;
            }

            return true;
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

            if (priority == DialoguePriority.Player)
            {
                activePlayerSession = session;
            }
        }

        private void OnSessionEnded(DialogueSession session)
        {
            if (activePlayerSession == session)
            {
                activePlayerSession = null;
            }
        }

        private void OnDestroy()
        {
            if (dialogueManager != null)
            {
                dialogueManager.SessionEnded -= OnSessionEnded;

                if (activePlayerSession != null)
                {
                    dialogueManager.EndSession(
                        activePlayerSession,
                        DialogueEndReason.Cancelled);

                    activePlayerSession = null;
                }
            }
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
