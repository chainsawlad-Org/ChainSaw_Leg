namespace ChainSawLeg.Game.Features.Dialogue
{
    public sealed class LocalizationEntry
    {
        public string Language { get; }
        public string Key { get; }
        public string Text { get; }

        public LocalizationEntry(string language, string key, string text)
        {
            Language = language;
            Key = key;
            Text = text;
        }
    }
}