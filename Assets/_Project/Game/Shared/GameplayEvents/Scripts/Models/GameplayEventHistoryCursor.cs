using System;

namespace ChainSawLeg.Game.Shared
{
    public readonly struct GameplayEventHistoryCursor
    {
        internal Guid SessionId { get; }
        internal long Position { get; }

        internal GameplayEventHistoryCursor(
            Guid sessionId,
            long position)
        {
            SessionId = sessionId;
            Position = position;
        }
    }
}