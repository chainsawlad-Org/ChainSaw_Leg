using System;

namespace ChainSawLeg.Shared
{
    public interface IGameplayEventDiagnostics
    {
        void ReportHandlerException(
            IGameplayEvent gameplayEvent,
            Exception exception);
    }
}