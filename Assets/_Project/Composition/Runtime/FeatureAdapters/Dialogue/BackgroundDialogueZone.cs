
using System;
using System.Collections.Generic;
using System.Threading;
using ChainSawLeg.Coordination.Runtime;
using ChainSawLeg.Features.Dialogue;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class BackgroundDialogueZone : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private Rigidbody2D playerRigidbody;

        [Header("Dialogue Sequence")]
        [SerializeField] private List<string> dialogueIds = new();

        [SerializeField, Min(0f)]
        private float delayBetweenDialogues = 5f;

        [SerializeField]
        private bool randomOrder = true;

        [SerializeField]
        private bool repeatSequence = true;

        private BackgroundDialogueController dialogueController;

        private Collider2D zoneCollider;

        private readonly List<string> shuffledDialogueIds = new();

        private CancellationTokenSource sequenceCancellation;

        private DialogueSession currentSession;

        private bool isPlayerInside;
        private bool isInitialized;

        [Inject]
        public void Construct(
            BackgroundDialogueController dialogueController)
        {
            this.dialogueController = dialogueController
                ?? throw new ArgumentNullException(nameof(dialogueController));

            dialogueController.SessionEnded += OnSessionEnded;
        }

        private void Awake()
        {
            zoneCollider = GetComponent<Collider2D>();

            if (!zoneCollider.isTrigger)
            {
                Debug.LogError(
                    $"Collider on '{name}' must have Is Trigger enabled.",
                    this);

                enabled = false;
                return;
            }

            if (playerRigidbody == null)
            {
                Debug.LogError(
                    $"Player Rigidbody2D is not assigned on '{name}'.",
                    this);

                enabled = false;
                return;
            }

            if (dialogueIds == null || dialogueIds.Count == 0)
            {
                Debug.LogError(
                    $"No dialogue IDs configured on '{name}'.",
                    this);

                enabled = false;
                return;
            }

            foreach (string dialogueId in dialogueIds)
            {
                if (string.IsNullOrWhiteSpace(dialogueId))
                {
                    Debug.LogError(
                        $"Empty dialogue ID found on '{name}'.",
                        this);

                    enabled = false;
                    return;
                }
            }

            isInitialized = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayerCollider(other))
                return;

            if (isPlayerInside)
                return;

            isPlayerInside = true;

            Debug.Log(
                $"Player entered Background Dialogue Zone: {name}",
                this);

            StartSequence();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayerCollider(other))
                return;

            if (!isPlayerInside)
                return;

            isPlayerInside = false;

            Debug.Log(
                $"Player exited Background Dialogue Zone: {name}",
                this);

            StopSequence();
        }

        private void StartSequence()
        {
            if (!isInitialized || sequenceCancellation != null)
                return;

            if (dialogueController == null)
            {
                Debug.LogError(
                    $"BackgroundDialogueController is not injected on '{name}'.",
                    this);

                return;
            }

            sequenceCancellation = new CancellationTokenSource();

            RunSequenceAsync(sequenceCancellation.Token).Forget();
        }

        private async UniTaskVoid RunSequenceAsync(
            System.Threading.CancellationToken cancellationToken)
        {
            try
            {
                do
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    PrepareDialogueSequence();

                    for (int i = 0; i < shuffledDialogueIds.Count; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        string dialogueId = shuffledDialogueIds[i];

                        DialogueStartResult result =
                            dialogueController.TryStart(dialogueId);

                        if (!result.Success || result.Session == null)
                        {
                            Debug.LogWarning(
                                $"Background dialogue '{dialogueId}' could not start. " +
                                $"Failure: {result.Failure}",
                                this);

                            return;
                        }

                        DialogueSession session = result.Session;

                        currentSession = session;

                        await UniTask.WaitUntil(
                            () => currentSession != session,
                            cancellationToken: cancellationToken);

                        if (session.EndReason != DialogueEndReason.Completed)
                        {
                            Debug.Log(
                                $"Background sequence stopped because dialogue " +
                                $"'{dialogueId}' ended with reason: {session.EndReason}.",
                                this);

                            return;
                        }

                        if (i < shuffledDialogueIds.Count - 1 || repeatSequence)
                        {
                            await UniTask.Delay(
                                TimeSpan.FromSeconds(delayBetweenDialogues),
                                cancellationToken: cancellationToken);
                        }
                    }

                } while (repeatSequence);

            }
            catch (OperationCanceledException)
            {
                // Expected when the player leaves the zone.
            }
            finally
            {
                if (sequenceCancellation != null &&
                    sequenceCancellation.Token == cancellationToken)
                {
                    sequenceCancellation.Dispose();
                    sequenceCancellation = null;
                }
            }
        }

        private void PrepareDialogueSequence()
        {
            shuffledDialogueIds.Clear();
            shuffledDialogueIds.AddRange(dialogueIds);

            if (!randomOrder || shuffledDialogueIds.Count < 2)
                return;

            for (int i = shuffledDialogueIds.Count - 1; i > 0; i--)
            {
                int randomIndex = UnityEngine.Random.Range(0, i + 1);

                (shuffledDialogueIds[i], shuffledDialogueIds[randomIndex]) =
                    (shuffledDialogueIds[randomIndex], shuffledDialogueIds[i]);
            }
        }

        private void StopSequence()
        {
            sequenceCancellation?.Cancel();

            if (currentSession != null)
            {
                dialogueController.TryStop(
                    currentSession,
                    DialogueEndReason.Cancelled);
            }
        }

        private void OnSessionEnded(DialogueSession session)
        {
            if (session == null || currentSession != session)
                return;

            currentSession = null;
        }

        private bool IsPlayerCollider(Collider2D other)
        {
            return other.attachedRigidbody == playerRigidbody;
        }

        private void OnDestroy()
        {
            if (dialogueController != null)
            {
                dialogueController.SessionEnded -= OnSessionEnded;
            }

            StopSequence();
        }
    }
}
