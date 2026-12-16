
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LocalizationValidator
    {
        public bool Validate(LocalizationJsonData data)
        {
            if (data == null)
            {
                Debug.LogError(
                    "[LocalizationValidator] Localization JSON data is null.");
                return false;
            }

            if (data.Localization == null)
            {
                Debug.LogError(
                    "[LocalizationValidator] JSON does not contain 'Localization'.");
                return false;
            }

            if (data.LocalizationChoices == null)
            {
                Debug.LogError(
                    "[LocalizationValidator] JSON does not contain 'LocalizationChoices'.");
                return false;
            }

            HashSet<string> uniqueEntries = new HashSet<string>();

            if (!ValidateCollection(
                    data.Localization,
                    "Localization",
                    uniqueEntries))
            {
                return false;
            }

            if (!ValidateCollection(
                    data.LocalizationChoices,
                    "LocalizationChoices",
                    uniqueEntries))
            {
                return false;
            }

            return true;
        }

        private bool ValidateCollection(
            List<LocalizationJsonEntry> entries,
            string collectionName,
            HashSet<string> uniqueEntries)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                LocalizationJsonEntry entry = entries[i];

                if (entry == null)
                {
                    Debug.LogError(
                        $"[LocalizationValidator] {collectionName}: " +
                        $"entry at index {i} is null.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(entry.language))
                {
                    Debug.LogError(
                        $"[LocalizationValidator] {collectionName}: " +
                        $"language is empty at index {i}.");
                    return false;
                }

                string language = entry.language.Trim();

                if (!LocalizationLanguages.IsSupported(language))
                {
                    Debug.LogError(
                        $"[LocalizationValidator] {collectionName}: " +
                        $"unsupported language '{language}' at index {i}.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(entry.key))
                {
                    Debug.LogError(
                        $"[LocalizationValidator] {collectionName}: " +
                        $"key is empty at index {i}.");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(entry.text))
                {
                    Debug.LogError(
                        $"[LocalizationValidator] {collectionName}: " +
                        $"text is empty at index {i}.");
                    return false;
                }

                string key = entry.key.Trim();
                string uniqueKey = $"{language}:{key}";

                if (!uniqueEntries.Add(uniqueKey))
                {
                    Debug.LogError(
                        $"[LocalizationValidator] Duplicate localization entry: " +
                        $"language '{language}', key '{key}'.");
                    return false;
                }
            }

            return true;
        }
    }
}
