using System.Collections.Generic;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LocalizationBuilder
    {
        public List<LocalizationEntry> Build(
            LocalizationJsonData data)
        {
            List<LocalizationEntry> result =
                new List<LocalizationEntry>();

            AddEntries(data.Localization, result);
            AddEntries(data.LocalizationChoices, result);

            return result;
        }

        private void AddEntries(
            List<LocalizationJsonEntry> entries,
            List<LocalizationEntry> result)
        {
            foreach (LocalizationJsonEntry entry in entries)
            {
                result.Add(
                    new LocalizationEntry(
                        entry.language.Trim(),
                        entry.key.Trim(),
                        entry.text));
            }
        }
    }
}