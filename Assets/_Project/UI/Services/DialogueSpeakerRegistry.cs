using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.UI
{
    public sealed class DialogueSpeakerRegistry : IDialogueSpeakerRegistry
    {
        private readonly Dictionary<string, Transform> speakers = new();

        public void Register(string speakerId, Transform speaker)
        {
            if (string.IsNullOrWhiteSpace(speakerId))
                throw new ArgumentException(
                    "Speaker ID cannot be empty.",
                    nameof(speakerId));

            if (speaker == null)
                throw new ArgumentNullException(nameof(speaker));

            if (speakers.TryGetValue(speakerId, out Transform existing))
            {
                if (existing == speaker)
                    return;

                throw new InvalidOperationException(
                    $"Speaker with ID '{speakerId}' is already registered.");
            }

            speakers.Add(speakerId, speaker);
        }

        public void Unregister(string speakerId, Transform speaker)
        {
            if (string.IsNullOrWhiteSpace(speakerId) || speaker == null)
                return;

            if (speakers.TryGetValue(speakerId, out Transform existing) &&
                existing == speaker)
            {
                speakers.Remove(speakerId);
            }
        }

        public bool TryGetSpeaker(
            string speakerId,
            out Transform speaker)
        {
            if (string.IsNullOrWhiteSpace(speakerId))
            {
                speaker = null;
                return false;
            }

            return speakers.TryGetValue(speakerId, out speaker);
        }
    }
}