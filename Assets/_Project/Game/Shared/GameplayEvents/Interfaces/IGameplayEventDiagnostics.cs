using System;

namespace ChainSawLeg.Shared.GameplayEvents
{
    public interface IGameplayEventDiagnostics
    {
        void ReportHandlerException(
            IGameplayEvent gameplayEvent,
            Exception exception);
    }
}