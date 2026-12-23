using System;
using System.Collections.Generic;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LocalizationDatabase
    {
        private readonly Dictionary<string, Dictionary<string, string>>
            translations;

        public LocalizationDatabase(
            IReadOnlyList<LocalizationEntry> entries)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            translations =
                new Dictionary<string, Dictionary<string, string>>(
                    StringComparer.Ordinal);

            foreach (LocalizationEntry entry in entries)
            {
                if (!translations.TryGetValue(
                        entry.Language,
                        out var languageEntries))
                {
                    languageEntries =
                        new Dictionary<string, string>(
                            StringComparer.Ordinal);

                    translations.Add(
                        entry.Language,
                        languageEntries);
                }

                languageEntries.Add(entry.Key, entry.Text);
            }
        }

        public bool TryGetText(
            string language,
            string key,
            out string text)
        {
            text = null;

            if (string.IsNullOrWhiteSpace(language) ||
                string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            if (!translations.TryGetValue(
                    language,
                    out var languageEntries))
            {
                return false;
            }

            return languageEntries.TryGetValue(key, out text);
        }
    }
}