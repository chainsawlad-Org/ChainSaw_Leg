using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueSpeaker : MonoBehaviour
    {
        [SerializeField]
        private string speakerId;

        [SerializeField]
        private Transform dialogueAnchor;

        public string SpeakerId => speakerId;

        public Transform DialogueAnchor => dialogueAnchor != null ? dialogueAnchor : transform;
    }
}