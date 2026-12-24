using System;

namespace ChainSawLeg.Game.Shared
{
    public interface IGameplayEventDiagnostics
    {
        void ReportHandlerException(
            IGameplayEvent gameplayEvent,
            Exception exception);
    }
}