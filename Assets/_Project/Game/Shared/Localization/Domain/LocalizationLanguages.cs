using System;
using System.Collections.Generic;

namespace ChainSawLeg.Game.Shared
{
    public static class LocalizationLanguages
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

        public const string DefaultLanguage = "ru";

        public static bool IsSupported(string language)
        {
            return !string.IsNullOrWhiteSpace(language)
                && SupportedLanguages.Contains(language.Trim());
        }
    }
}