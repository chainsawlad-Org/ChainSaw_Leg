
using System;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LanguageService : ILanguageService
    {
        public string CurrentLanguage { get; private set; } =
            LocalizationLanguages.DefaultLanguage;

        public event Action<string> LanguageChanged;

        public void SetLanguage(string language)
        {
            if (string.IsNullOrWhiteSpace(language))
            {
                throw new ArgumentException(
                    "Language cannot be null or empty.",
                    nameof(language));
            }

            language = language.Trim();

            if (!LocalizationLanguages.IsSupported(language))
            {
                throw new ArgumentException(
                    $"Unsupported language: '{language}'.",
                    nameof(language));
            }

            if (CurrentLanguage == language)
                return;

            CurrentLanguage = language;

            LanguageChanged?.Invoke(CurrentLanguage);
        }
    }
}
