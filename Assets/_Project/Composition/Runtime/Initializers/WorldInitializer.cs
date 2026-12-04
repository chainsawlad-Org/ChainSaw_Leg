
using System;
using ChainSawLeg.Application;
using ChainSawLeg.Features.Exploration;
using ChainSawLeg.Features.Exploration.Save;
using ChainSawLeg.Features.Minigames;
using ChainSawLeg.Game.Shared;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class WorldInitializer : IInitializable
    {
        private readonly GarbageTrigger garbageTrigger;
        private readonly EnemyFlySpawner enemyFlySpawner;
        private readonly IGameObjectSpawner gameObjectSpawner;
        private readonly PlayerMovement playerMovement;
        private readonly CameraFlow cameraFlow;

        private readonly ExplorationPlayerRegistry playerRegistry;
        private readonly MiniGameReturnPositionStore returnPositionStore;
        private readonly ColledgeManager colledgeManager;

        public WorldInitializer(
            GarbageTrigger garbageTrigger,
            EnemyFlySpawner enemyFlySpawner,
            IGameObjectSpawner gameObjectSpawner,
            PlayerMovement playerMovement,
            CameraFlow cameraFlow,
            ExplorationPlayerRegistry playerRegistry,
            MiniGameReturnPositionStore returnPositionStore,
            ColledgeManager colledgeManager)
        {
            this.garbageTrigger = garbageTrigger;
            this.enemyFlySpawner = enemyFlySpawner;
            this.gameObjectSpawner = gameObjectSpawner;
            this.playerMovement = playerMovement;
            this.cameraFlow = cameraFlow;
            this.playerRegistry = playerRegistry;
            this.returnPositionStore = returnPositionStore;
            this.colledgeManager = colledgeManager;
        }

        public void Initialize()
        {
            if (playerMovement == null)
            {
                throw new InvalidOperationException(
                    "PlayerMovement is not assigned.");
            }

            Rigidbody2D playerRigidbody =
                playerMovement.GetComponent<Rigidbody2D>();

            if (playerRigidbody == null)
            {
                throw new InvalidOperationException(
                    "Player Rigidbody2D is missing.");
            }

            enemyFlySpawner.Initialize(
                gameObjectSpawner,
                playerRigidbody,
                cameraFlow);

            garbageTrigger.Initialize(
                cameraFlow,
                enemyFlySpawner);

            RestoreMiniGameReturnStateAsync().Forget();
        }

        private async UniTaskVoid RestoreMiniGameReturnStateAsync()
        {
            if (!returnPositionStore.TryConsume(
                    out MiniGameReturnState state))
            {
                return;
            }

            if (!playerRegistry.IsPlayerAvailable)
            {
                throw new InvalidOperationException(
                    "Player is not registered. Cannot restore mini-game return state.");
            }

            if (colledgeManager == null)
            {
                throw new InvalidOperationException(
                    "ColledgeManager is not assigned.");
            }

            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);

            colledgeManager.RestoreFloorImmediately(state.FloorIndex);

            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);


            colledgeManager.RestoreStateImmediately(
                state.FloorIndex,
                state.RoomIndex);

            playerRegistry.RestorePosition(
                state.PositionX,
                state.PositionY);

            Debug.Log(
                $"[WorldInitializer] Mini-game return state restored. " +
                $"Floor: {state.FloorIndex}, " +
                $"Room: {state.RoomIndex}, " +
                $"Position: ({state.PositionX}, {state.PositionY}).");
        }
    }
}
