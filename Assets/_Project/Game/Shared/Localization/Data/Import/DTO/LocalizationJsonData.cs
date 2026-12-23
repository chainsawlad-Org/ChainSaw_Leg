using System;
using System.Collections.Generic;


namespace ChainSawLeg.Game.Shared
{
    [Serializable]
    public class LocalizationJsonData
    {
        public List<LocalizationJsonEntry> Localization;
        public List<LocalizationJsonEntry> LocalizationChoices;
    }

    [Serializable]
    public class LocalizationJsonEntry
    {
        public string language;
        public string key;
        public string text;
    }
}