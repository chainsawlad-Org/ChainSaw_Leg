using UnityEngine;

namespace ChainSawLeg.UI
{
    public interface IDialogueSpeakerRegistry
    {
        void Register(string speakerId, Transform speaker);
        void Unregister(string speakerId, Transform speaker);

        bool TryGetSpeaker(
            string speakerId,
            out Transform speaker);
    }
}