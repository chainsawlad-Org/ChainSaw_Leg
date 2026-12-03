
namespace ChainSawLeg.Application
{
    public sealed class MiniGameReturnPositionStore
    {
        private MiniGameReturnState returnState;
        private bool hasState;

        public void Save(MiniGameReturnState state)
        {
            returnState = state;
            hasState = true;
        }

        public bool TryConsume(out MiniGameReturnState state)
        {
            state = returnState;

            if (!hasState)
                return false;

            hasState = false;
            return true;
        }

        public void Clear()
        {
            hasState = false;
        }
    }
}
