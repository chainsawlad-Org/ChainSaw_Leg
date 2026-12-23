using System;

namespace ChainSawLeg.Game.Shared
{
    public interface ILanguageService
    {
        string CurrentLanguage { get; }
        event Action<string> LanguageChanged;
        void SetLanguage(string language);
    }

}