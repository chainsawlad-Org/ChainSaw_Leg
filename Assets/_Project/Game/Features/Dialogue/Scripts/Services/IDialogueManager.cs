
using System;
using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public interface IDialogueManager
    {
        IReadOnlyCollection<DialogueSession> ActiveSessions { get; }

        event Action<DialogueSession> SessionEnded;

        DialogueStartResult TryStart(DialogueSessionRequest request);

        void EndSession(
            DialogueSession session,
            DialogueEndReason reason);

        void CancelAll();
    }
}
