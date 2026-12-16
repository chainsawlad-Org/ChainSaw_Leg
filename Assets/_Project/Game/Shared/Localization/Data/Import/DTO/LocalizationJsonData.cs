using System;
using System.Collections.Generic;


namespace ChainSawLeg.Game.Shared
{
    public class LocalizationJsonData
    {
        public List<LocalizationJsonEntry> Localization;
        public List<LocalizationJsonEntry> LocalizationChoices;
    }

    public class LocalizationJsonEntry
    {
        public string language;
        public string key;
        public string text;
    }
}