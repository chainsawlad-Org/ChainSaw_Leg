
namespace ChainSawLeg.Features.Dialogue
{
    public interface IBubbleDialogueTextProgress
    {
        bool IsTyping { get; }
        bool HasNextPage { get; }

        void CompleteTyping();
        void ShowNextPage();
    }
}
