namespace ChainSawLeg.Features.Dialogue
{
    public interface IBubbleDialogueTextProgress
    {
        bool IsTyping { get; }

        void CompleteTyping();
    }
}