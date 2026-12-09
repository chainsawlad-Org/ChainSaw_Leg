using System.Collections.Generic;

namespace ChainSawLeg.Game.Features.Dialogue
{
    public sealed class DialogueLocalizationDatabase
    {
        private readonly IReadOnlyDictionary<string, string> entries;

        public DialogueLocalizationDatabase(IReadOnlyDictionary<string, string> entries)
        {
            this.entries = entries;
        }

        public bool TryGetText(string key, out string text)
        {
            return entries.TryGetValue(key, out text);
        }
    }
}