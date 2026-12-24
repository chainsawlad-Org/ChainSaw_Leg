using System;
using ChainSawLeg.Game.Shared;
using UnityEngine;

namespace ChainSawLeg.Infrastructure
{
    public sealed class GameplayEventDiagnostics : IGameplayEventDiagnostics
    {
        public void ReportHandlerException(
            IGameplayEvent gameplayEvent,
            Exception exception)
        {
            if (gameplayEvent == null)
            {
                throw new ArgumentNullException(nameof(gameplayEvent));
            }

            if (exception == null)
            {
                throw new ArgumentNullException(nameof(exception));
            }

            string message =
                "[Gameplay Event System] Subscriber handler failed.\n" +
                $"Event ID: {gameplayEvent.EventId}\n" +
                $"Event Type: {gameplayEvent.EventType}\n" +
                $"Source ID: {gameplayEvent.SourceId}\n" +
                $"Timestamp: {gameplayEvent.Timestamp:O}\n" +
                $"Exception: {exception}";

            Debug.LogError(message);
        }
    }
}