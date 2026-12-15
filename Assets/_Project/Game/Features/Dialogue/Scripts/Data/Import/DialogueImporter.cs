using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueImporter
    {
        private readonly DialogueJsonReader reader;
        private readonly DialogueValidator validator;
        private readonly DialogueBuilder builder;

        public DialogueImporter(
            DialogueJsonReader reader,
            DialogueValidator validator,
            DialogueBuilder builder)
        {
            this.reader = reader;
            this.validator = validator;
            this.builder = builder;
        }

        public DialogueBuildResult Import(string jsonPath)
        {
            Debug.Log($"[DialogueImporter] Starting import: {jsonPath}");

            DialogueJsonData data = reader.Read(jsonPath);

            if (data == null)
            {
                Debug.LogError(
                    "[DialogueImporter] FAILED: Reader returned null. " +
                    "Check JSON file, path and deserialization.");

                return null;
            }

            Debug.Log(
                $"[DialogueImporter] JSON read successfully. " +
                $"Dialogues: {data.Dialogues?.Count ?? 0}, " +
                $"Nodes: {data.Nodes?.Count ?? 0}, " +
                $"Choices: {data.Choices?.Count ?? 0}, " +
                $"Outcomes: {data.Outcomes?.Count ?? 0}");

            if (!validator.Validate(data))
            {
                Debug.LogError(
                    "[DialogueImporter] FAILED: Validation failed. " +
                    "See DialogueValidator errors above.");

                return null;
            }

            Debug.Log("[DialogueImporter] Validation successful.");

            DialogueBuildResult result = builder.Build(data);

            if (result == null)
            {
                Debug.LogError(
                    "[DialogueImporter] FAILED: Builder returned null.");

                return null;
            }

            Debug.Log(
                $"[DialogueImporter] Import successful. " +
                $"Built dialogues: {result.Dialogues.Count}, " +
                $"Outcomes: {result.Outcomes.Count}");

            return result;
        }
    }
}