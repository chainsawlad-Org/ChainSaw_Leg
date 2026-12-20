using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.UI;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class DialogueSpeakerRegistryInitializer :
        IInitializable,
        IDisposable
    {
        private readonly IDialogueSpeakerRegistry registry;
        private readonly List<DialogueSpeaker> speakers;

        public DialogueSpeakerRegistryInitializer(
            IDialogueSpeakerRegistry registry,
            List<DialogueSpeaker> speakers)
        {
            this.registry = registry;
            this.speakers = speakers;
        }

        public void Initialize()
        {
            foreach (DialogueSpeaker speaker in speakers)
            {
                if (speaker == null)
                    continue;

                registry.Register(
                    speaker.SpeakerId,
                    speaker.transform);
            }
        }

        public void Dispose()
        {
            foreach (DialogueSpeaker speaker in speakers)
            {
                if (speaker == null)
                    continue;

                registry.Unregister(
                    speaker.SpeakerId,
                    speaker.transform);
            }
        }
    }
}