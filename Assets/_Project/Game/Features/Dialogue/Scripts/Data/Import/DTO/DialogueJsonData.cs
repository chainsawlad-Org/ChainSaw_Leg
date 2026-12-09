using System.Collections.Generic;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueJsonData
    {
        public List<DialogueJsonEntry> Dialogues { get; set; }
        public List<DialogueNodeJsonEntry> Nodes { get; set; }
        public List<DialogueChoiceJsonEntry> Choices { get; set; }
        public List<DialogueOutcomeJsonEntry> Outcomes { get; set; }

        public List<DialogueLocalizationJsonEntry> Localization { get; set; }
        public List<DialogueLocalizationJsonEntry> ChoiceLocalization { get; set; }
    }
}
