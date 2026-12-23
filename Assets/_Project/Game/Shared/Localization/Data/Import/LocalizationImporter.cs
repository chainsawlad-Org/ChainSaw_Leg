using UnityEngine;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LocalizationImporter
    {
        private readonly LocalizationJsonReader reader;
        private readonly LocalizationValidator validator;
        private readonly LocalizationBuilder builder;

        public LocalizationImporter(
            LocalizationJsonReader reader,
            LocalizationValidator validator,
            LocalizationBuilder builder)
        {
            this.reader = reader;
            this.validator = validator;
            this.builder = builder;
        }

        public LocalizationDatabase Import(string filePath)
        {
            LocalizationJsonData data = reader.Read(filePath);

            if (data == null)
            {
                Debug.LogError(
                    "Localization import failed: " +
                    "could not read JSON data.");

                return null;
            }

            if (!validator.Validate(data))
            {
                Debug.LogError(
                    "Localization import failed: " +
                    "validation error.");

                return null;
            }

            var entries = builder.Build(data);

            LocalizationDatabase database =
                new LocalizationDatabase(entries);

            Debug.Log(
                $"Localization imported successfully. " +
                $"Entries: {entries.Count}");

            return database;
        }
    }
}