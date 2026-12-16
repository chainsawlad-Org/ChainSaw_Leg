
using System;
using System.IO;
using System.Text;
using ChainSawLeg.Game.Shared;
using UnityEditor;
using UnityEngine;

public static class LocalizationImporterTest
{
    private const string JsonRelativePath =
        "_Project/Game/Shared/Localization/Data/Replicas/Localization.json";

    [MenuItem("ChainSawLeg/Localization/Tests/Test Importer")]
    public static void TestImporter()
    {
        try
        {
            string jsonPath = Path.Combine(
                Application.dataPath,
                JsonRelativePath);

            Require(
                File.Exists(jsonPath),
                $"Localization JSON file not found: {jsonPath}");

            LocalizationJsonReader reader =
                new LocalizationJsonReader();

            LocalizationJsonData sourceData =
                reader.Read(jsonPath);

            Require(
                sourceData != null,
                "Failed to read Localization JSON.");

            Require(
                sourceData.Localization != null,
                "Localization collection is null.");

            Require(
                sourceData.LocalizationChoices != null,
                "LocalizationChoices collection is null.");

            LocalizationImporter importer =
                new LocalizationImporter(
                    new LocalizationJsonReader(),
                    new LocalizationValidator(),
                    new LocalizationBuilder());

            LocalizationDatabase database =
                importer.Import(jsonPath);

            Require(
                database != null,
                "Localization import failed.");

            int localizationCount =
                sourceData.Localization.Count;

            int choicesCount =
                sourceData.LocalizationChoices.Count;

            int totalCount =
                localizationCount + choicesCount;

            Require(
                totalCount > 0,
                "Localization JSON contains no entries.");

            var report = new StringBuilder();

            report.AppendLine("========================================");
            report.AppendLine("LOCALIZATION IMPORTER TEST");
            report.AppendLine("========================================");
            report.AppendLine("JSON reading: SUCCESS");
            report.AppendLine("Validation: SUCCESS");
            report.AppendLine("Builder: SUCCESS");
            report.AppendLine("Database creation: SUCCESS");
            report.AppendLine();

            report.AppendLine($"File: {jsonPath}");
            report.AppendLine();

            report.AppendLine("----------------------------------------");
            report.AppendLine("COLLECTIONS");
            report.AppendLine("----------------------------------------");

            report.AppendLine(
                $"Localization entries: {localizationCount}");

            report.AppendLine(
                $"LocalizationChoices entries: {choicesCount}");

            report.AppendLine(
                $"Total entries: {totalCount}");

            report.AppendLine();

            int verifiedLocalization = 0;
            int verifiedChoices = 0;

            foreach (LocalizationJsonEntry entry in sourceData.Localization)
            {
                VerifyEntry(database, entry, "Localization");
                verifiedLocalization++;
            }

            foreach (LocalizationJsonEntry entry in sourceData.LocalizationChoices)
            {
                VerifyEntry(database, entry, "LocalizationChoices");
                verifiedChoices++;
            }

            report.AppendLine("----------------------------------------");
            report.AppendLine("DATABASE VERIFICATION");
            report.AppendLine("----------------------------------------");

            report.AppendLine(
                $"Verified Localization entries: {verifiedLocalization}");

            report.AppendLine(
                $"Verified LocalizationChoices entries: {verifiedChoices}");

            report.AppendLine();

            report.AppendLine("========================================");
            report.AppendLine("RESULT: SUCCESS");
            report.AppendLine("========================================");

            Debug.Log(report.ToString());
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[LocalizationImporterTest] FAILED\n" +
                exception);
        }
    }

    private static void VerifyEntry(
        LocalizationDatabase database,
        LocalizationJsonEntry entry,
        string collectionName)
    {
        Require(
            entry != null,
            $"{collectionName} contains a null entry.");

        string language = entry.language.Trim();
        string key = entry.key.Trim();

        Require(
            database.TryGetText(
                language,
                key,
                out string actualText),
            $"Translation not found in database. " +
            $"Collection: {collectionName}, " +
            $"Language: {language}, Key: {key}");

        Require(
            actualText == entry.text,
            $"Translation text mismatch. " +
            $"Collection: {collectionName}, " +
            $"Language: {language}, Key: {key}");
    }

    private static void Require(
        bool condition,
        string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
