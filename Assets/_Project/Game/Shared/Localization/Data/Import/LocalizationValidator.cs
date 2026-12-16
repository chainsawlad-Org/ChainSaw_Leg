
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LocalizationValidator
    {
        private static readonly HashSet<string> SupportedLanguages =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "ru",
                "en",
                "es",
                "de",
                "vi"
            };

        public bool Validate(LocalizationJsonData data)
        {
            if (data == null)
            {
                Debug.LogError("Localization JSON data is null.");
                return false;
            }

            if (data.Localization == null)
            {
                Debug.LogError(
                    "Localization JSON does not contain 'Localization'.");

                return false;
            }

            if (data.LocalizationChoices == null)
            {
                Debug.LogError(
                    "Localization JSON does not contain 'LocalizationChoices'.");

                return false;
            }

            HashSet<string> uniqueEntries =
                new HashSet<string>(StringComparer.Ordinal);

            if (!ValidateEntries(
                    data.Localization,
                    "Localization",
                    uniqueEntries))
            {
                return false;
            }

            if (!ValidateEntries(
                    data.LocalizationChoices,
                    "LocalizationChoices",
                    uniqueEntries))
            {
                return false;
            }

            return true;
        }

        private bool ValidateEntries(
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
                        $"{collectionName}: entry at index {i} is null.");

                    return false;
                }

                if (string.IsNullOrWhiteSpace(entry.language))
                {
                    Debug.LogError(
                        $"{collectionName}: language is empty at index {i}.");

                    return false;
                }

                string language = entry.language.Trim();

                if (!SupportedLanguages.Contains(language))
                {
                    Debug.LogError(
                        $"{collectionName}: unsupported language '{language}' " +
                        $"at index {i}.");

                    return false;
                }

                if (string.IsNullOrWhiteSpace(entry.key))
                {
                    Debug.LogError(
                        $"{collectionName}: key is empty at index {i}.");

                    return false;
                }

                if (string.IsNullOrWhiteSpace(entry.text))
                {
                    Debug.LogError(
                        $"{collectionName}: text is empty " +
                        $"for key '{entry.key}'.");

                    return false;
                }

                string key = entry.key.Trim();

                string uniqueKey = $"{language}:{key}";

                if (!uniqueEntries.Add(uniqueKey))
                {
                    Debug.LogError(
                        $"Duplicate localization entry: " +
                        $"language '{language}', key '{key}'. " +
                        $"Collection: {collectionName}.");

                    return false;
                }
            }

            return true;
        }
    }
}
