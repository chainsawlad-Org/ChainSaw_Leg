namespace ChainSawLeg.Features.Dialogue
{
    public interface IBackgroundDialoguePresenter
    {
        bool TryBindSession(DialogueSession session);

        void UnbindSession(DialogueSession session);

        bool IsPresentationReady(DialogueSession session);

        bool IsTyping(DialogueSession session);

        bool HasNextPage(DialogueSession session);

        void CompleteTyping(DialogueSession session);

        void ShowNextPage(DialogueSession session);
    }
}