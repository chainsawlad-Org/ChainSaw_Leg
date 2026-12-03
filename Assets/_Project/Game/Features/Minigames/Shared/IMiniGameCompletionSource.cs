using System;

namespace ChainSawLeg.Features.Minigames
{
    public interface IMiniGameCompletionSource
    {
        event Action Completed;
    }
}