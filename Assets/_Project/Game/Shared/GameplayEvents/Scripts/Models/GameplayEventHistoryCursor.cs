namespace ChainSawLeg.Shared
{
    public readonly struct GameplayEventHistoryCursor
    {
        internal long Position { get; }

        internal GameplayEventHistoryCursor(long position)
        {
            Position = position;
        }
    }
}