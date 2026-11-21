
using System;
using System.Threading;
using ChainSawLeg.Application;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class StartMiniGameOnInteract : MonoBehaviour
    {
        [Header("Mini Game")]
        [SerializeField] private string sceneName;

        private GameStateMachine gameStateMachine;
        private bool isStarting;

        [Inject]
        public void Construct(GameStateMachine stateMachine)
        {
            gameStateMachine = stateMachine;
        }

        public void StartMiniGame()
        {
            if (isStarting)
                return;

            if (gameStateMachine == null)
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] GameStateMachine was not injected.",
                    this);

                return;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] Scene name is empty.",
                    this);

                return;
            }

            StartMiniGameAsync().Forget();
        }

        private async UniTaskVoid StartMiniGameAsync()
        {
            if (isStarting)
                return;

            isStarting = true;

            try
            {
                await gameStateMachine.ReplaceMainAsync<MiniGamePhase>(
                    phase => phase.SetScene(sceneName),
                    CancellationToken.None);

                Debug.Log(
                    $"[StartMiniGameOnInteract] Started mini-game scene '{sceneName}'.");
            }
            catch (Exception exception)
            {
                isStarting = false;
                Debug.LogException(exception, this);
            }
        }

        private void OnValidate()
        {
            sceneName = sceneName?.Trim();
        }
    }
}
