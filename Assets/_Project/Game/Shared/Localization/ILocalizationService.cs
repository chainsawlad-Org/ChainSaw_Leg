namespace ChainSawLeg.Game.Shared
{
    public interface ILocalizationService
    {
        bool IsInitialized { get; }
        string GetText(string key);
        bool TryGetText(string key, out string text);
    }
}