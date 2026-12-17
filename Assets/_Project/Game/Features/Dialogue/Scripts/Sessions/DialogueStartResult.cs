using System;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueStartResult
    {
        public bool Success { get; }
        public DialogueSession Session { get; }
        public DialogueStartFailure Failure { get; }

        private DialogueStartResult(
            bool success,
            DialogueSession session,
            DialogueStartFailure failure)
        {
            Success = success;
            Session = session;
            Failure = failure;
        }

        public static DialogueStartResult Started(DialogueSession session)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));

            return new DialogueStartResult(
                true,
                session,
                DialogueStartFailure.None);
        }

        public static DialogueStartResult Rejected(DialogueStartFailure failure)
        {
            if (failure == DialogueStartFailure.None)
            {
                throw new ArgumentException(
                    "Failure reason cannot be None.",
                    nameof(failure));
            }

            return new DialogueStartResult(
                false,
                null,
                failure);
        }
    }
}