using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Features.Quest;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class WorldQuestProgressionController : MonoBehaviour
    {
        [Header("Quest")]
        [SerializeField] private string requiredDialogueId;
        [SerializeField] private string questId;

        private IDialogueManager dialogueManager;
        private MissionProgressionService questService;
        private Collider2D wallCollider;

        private bool isOpened;

        [Inject]
        private void Construct(
            IDialogueManager dialogueManager,
            MissionProgressionService questService)
        {
            this.dialogueManager = dialogueManager;
            this.questService = questService;

            this.dialogueManager.SessionEnded += HandleSessionEnded;

            Debug.Log(
                "[WorldQuestProgressionController] Injected. " +
                $"Required dialogue: '{requiredDialogueId}', " +
                $"Quest: '{questId}'.",
                this);
        }

        private void Awake()
        {
            wallCollider = GetComponent<Collider2D>();

            if (wallCollider == null)
            {
                Debug.LogError(
                    "[WorldQuestProgressionController] " +
                    "No Collider2D found on InvisibleWall.",
                    this);
            }
        }

        private void OnDestroy()
        {
            if (dialogueManager != null)
            {
                dialogueManager.SessionEnded -= HandleSessionEnded;
            }
        }

        private void HandleSessionEnded(DialogueSession session)
        {
            if (session == null)
                return;

            Debug.Log(
                "[WorldQuestProgressionController] SessionEnded event received.",
                this);

            if (isOpened)
                return;

            if (session.EndReason != DialogueEndReason.Completed)
            {
                Debug.Log(
                    $"[WorldQuestProgressionController] Session ended with reason: " +
                    $"{session.EndReason}. Ignored.",
                    this);
                return;
            }

            Debug.Log(
                $"[WorldQuestProgressionController] " +
                $"Ended dialogue ID: '{session.DialogueId}'. " +
                $"Expected ID: '{requiredDialogueId}'.",
                this);

            if (session.DialogueId != requiredDialogueId)
                return;

            QuestStatus status = questService.GetStatus(questId);

            Debug.Log(
                $"[WorldQuestProgressionController] Quest '{questId}' status: {status}.",
                this);

            if (status != QuestStatus.InProgress)
            {
                Debug.LogWarning(
                    $"[WorldQuestProgressionController] " +
                    $"Quest '{questId}' is not InProgress. " +
                    $"Current status: {status}.",
                    this);

                return;
            }

            bool completed = questService.CompleteQuest(questId);

            Debug.Log(
                $"[WorldQuestProgressionController] CompleteQuest result: {completed}.",
                this);

            if (!completed)
            {
                Debug.LogWarning(
                    $"[WorldQuestProgressionController] " +
                    $"Could not complete quest '{questId}'.",
                    this);

                return;
            }

            if (wallCollider == null)
            {
                Debug.LogError(
                    "[WorldQuestProgressionController] " +
                    "Cannot open passage because Collider2D is missing.",
                    this);

                return;
            }

            isOpened = true;
            wallCollider.enabled = false;

            Debug.Log(
                "[WorldQuestProgressionController] SUCCESS: passage opened.",
                this);
        }
    }
}
