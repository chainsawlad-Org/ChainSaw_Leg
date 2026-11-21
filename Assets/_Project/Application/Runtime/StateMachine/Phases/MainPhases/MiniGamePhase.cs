using System;
using System.Threading;
using ChainSawLeg.Infrastructure;
using Cysharp.Threading.Tasks;

namespace ChainSawLeg.Application
{
    public sealed class MiniGamePhase : SceneGamePhase
    {
        private readonly GameStateMachine gameStateMachine;

        private string targetSceneName;

        protected override string SceneName => targetSceneName;

        public override bool AllowsGameplayInput => false;

        public MiniGamePhase(
            ISceneLoader sceneLoader,
            GameStateMachine gameStateMachine)
            : base(sceneLoader)
        {
            this.gameStateMachine = gameStateMachine;
        }

        public void SetScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new ArgumentException(
                    "Mini-game scene name cannot be empty.",
                    nameof(sceneName));
            }

            targetSceneName = sceneName;
        }

        public override UniTask EnterAsync(
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                throw new InvalidOperationException(
                    "Mini-game scene was not configured.");
            }

            return base.EnterAsync(cancellationToken);
        }

        public UniTask ReturnToExplorationAsync(
            CancellationToken cancellationToken = default)
        {
            return gameStateMachine.ReplaceMainAsync<ExplorationPhase>(
                cancellationToken);
        }

        public override UniTask Exit()
        {
            targetSceneName = null;

            return base.Exit();
        }
    }
}