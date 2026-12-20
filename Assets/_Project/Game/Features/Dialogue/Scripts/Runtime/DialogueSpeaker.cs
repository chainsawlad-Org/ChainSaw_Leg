using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueSpeaker : MonoBehaviour
    {
        [SerializeField]
        private string speakerId;

        public string SpeakerId => speakerId;
    }
}