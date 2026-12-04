
using System;
using System.Threading;
using ChainSawLeg.Application;
using ChainSawLeg.Features.Minigames;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class MiniGameCompletionAdapter : MonoBehaviour
    {
        [Header("Mini Game")]
        [SerializeField] private MonoBehaviour completionSourceBehaviour;

        private GameStateMachine gameStateMachine;
        private IMiniGameCompletionSource completionSource;

        private bool isReturning;

        [Inject]
        public void Construct(GameStateMachine stateMachine)
        {
            gameStateMachine = stateMachine;
        }

        private void Start()
        {
            if (gameStateMachine == null)
            {
                Debug.LogError(
                    "[MiniGameCompletionAdapter] GameStateMachine was not injected.",
                    this);

                enabled = false;
                return;
            }

            if (completionSourceBehaviour == null)
            {
                Debug.LogError(
                    "[MiniGameCompletionAdapter] Completion source is not assigned.",
                    this);

                enabled = false;
                return;
            }

            completionSource =
                completionSourceBehaviour as IMiniGameCompletionSource;

            if (completionSource == null)
            {
                Debug.LogError(
                    "[MiniGameCompletionAdapter] Assigned component does not implement IMiniGameCompletionSource.",
                    completionSourceBehaviour);

                enabled = false;
                return;
            }

            completionSource.Completed += HandleCompleted;
        }

        private void OnDestroy()
        {
            if (completionSource != null)
            {
                completionSource.Completed -= HandleCompleted;
            }
        }

        private void HandleCompleted()
        {
            if (isReturning)
                return;

            isReturning = true;

            ReturnToExplorationAsync().Forget();
        }

        private async UniTaskVoid ReturnToExplorationAsync()
        {
            try
            {
                Debug.Log(
                    "[MiniGameCompletionAdapter] Mini-game completed. Returning to Exploration.");

                await gameStateMachine.ReplaceMainAsync<ExplorationPhase>(
                    CancellationToken.None);
            }
            catch (Exception exception)
            {
                isReturning = false;
                Debug.LogException(exception, this);
            }
        }
    }
}
