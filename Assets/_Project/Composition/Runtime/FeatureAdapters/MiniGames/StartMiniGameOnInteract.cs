
using System;
using System.Threading;
using ChainSawLeg.Application;
using ChainSawLeg.Features.Exploration;
using ChainSawLeg.Features.Exploration.Save;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class StartMiniGameOnInteract : MonoBehaviour
    {
        [Header("Mini Game")]
        [SerializeField] private string sceneName;

        [Header("World State")]
        [SerializeField] private ColledgeManager colledgeManager;

        private GameStateMachine gameStateMachine;
        private ExplorationPlayerRegistry playerRegistry;
        private MiniGameReturnPositionStore returnPositionStore;

        private bool isStarting;

        [Inject]
        public void Construct(
            GameStateMachine stateMachine,
            ExplorationPlayerRegistry playerRegistry,
            MiniGameReturnPositionStore returnPositionStore)
        {
            gameStateMachine = stateMachine;
            this.playerRegistry = playerRegistry;
            this.returnPositionStore = returnPositionStore;
        }

        public void StartMiniGame()
        {
            if (isStarting)
                return;

            if (gameStateMachine == null)
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] GameStateMachine is not injected.",
                    this);
                return;
            }

            if (playerRegistry == null || !playerRegistry.IsPlayerAvailable)
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] Player is not available.",
                    this);
                return;
            }

            if (returnPositionStore == null)
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] ReturnPositionStore is not injected.",
                    this);
                return;
            }

            if (colledgeManager == null)
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] ColledgeManager is not assigned.",
                    this);
                return;
            }

            if (colledgeManager.IsTransitioning)
            {
                Debug.LogWarning(
                    "[StartMiniGameOnInteract] Cannot start mini-game during floor transition.",
                    this);
                return;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] Mini-game scene name is empty.",
                    this);
                return;
            }

            int floorIndex = colledgeManager.CurrentFloorIndex;
            int roomIndex = colledgeManager.GetActiveRoomIndex();

            if (roomIndex < 0)
            {
                Debug.LogError(
                    "[StartMiniGameOnInteract] No active room found on current floor.",
                    this);
                return;
            }

            returnPositionStore.Save(
                new MiniGameReturnState(
                    playerRegistry.PositionX,
                    playerRegistry.PositionY,
                    floorIndex,
                    roomIndex));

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
                    $"[StartMiniGameOnInteract] Started mini-game scene '{sceneName}'.",
                    this);
            }
            catch (Exception exception)
            {
                returnPositionStore.Clear();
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
