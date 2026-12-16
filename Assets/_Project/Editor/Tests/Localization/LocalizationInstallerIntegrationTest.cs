
using System;
using System.IO;
using System.Text;
using ChainSawLeg.Composition;
using ChainSawLeg.Game.Shared;
using UnityEditor;
using UnityEngine;
using Zenject;

public static class LocalizationInstallerIntegrationTest
{
    private const string JsonRelativePath =
        "_Project/Game/Shared/Localization/Data/Replicas/Localization.json";

    [MenuItem("ChainSawLeg/Localization/Tests/Test Installer Integration")]
    public static async void RunTest()
    {
        LocalizationService service = null;

        try
        {
            string jsonPath = Path.Combine(
                Application.dataPath,
                JsonRelativePath);

            Require(
                File.Exists(jsonPath),
                $"Localization JSON file not found: {jsonPath}");

            // Read source data to find a key available in both languages.
            LocalizationJsonReader sourceReader =
                new LocalizationJsonReader();

            LocalizationJsonData sourceData =
                sourceReader.Read(jsonPath);

            Require(
                sourceData != null,
                "Failed to read Localization JSON.");

            Require(
                sourceData.Localization != null,
                "Localization collection is null.");

            Require(
                sourceData.LocalizationChoices != null,
                "LocalizationChoices collection is null.");

            Require(
                TryFindCommonTranslation(
                    sourceData,
                    "ru",
                    "en",
                    out string sharedKey,
                    out string russianText,
                    out string englishText),
                "Could not find a localization key available in both " +
                "Russian and English. Add at least one shared key to JSON.");

            // Create container and install Localization.
            DiContainer container = new DiContainer();

            LocalizationInstaller.Install(container);

            // Resolve dependencies.
            LocalizationJsonReader reader =
                container.Resolve<LocalizationJsonReader>();

            LocalizationValidator validator =
                container.Resolve<LocalizationValidator>();

            LocalizationBuilder builder =
                container.Resolve<LocalizationBuilder>();

            LocalizationImporter importer =
                container.Resolve<LocalizationImporter>();

            LanguageService languageServiceInstance =
                container.Resolve<LanguageService>();

            ILanguageService languageService =
                container.Resolve<ILanguageService>();

            service =
                container.Resolve<LocalizationService>();

            IApplicationService applicationService =
                container.Resolve<IApplicationService>();

            // Verify dependency resolution.
            Require(reader != null,
                "LocalizationJsonReader could not be resolved.");

            Require(validator != null,
                "LocalizationValidator could not be resolved.");

            Require(builder != null,
                "LocalizationBuilder could not be resolved.");

            Require(importer != null,
                "LocalizationImporter could not be resolved.");

            Require(languageService != null,
                "ILanguageService could not be resolved.");

            Require(service != null,
                "LocalizationService could not be resolved.");

            Require(applicationService != null,
                "IApplicationService could not be resolved.");

            // Verify singleton instances.
            Require(
                ReferenceEquals(
                    languageServiceInstance,
                    languageService),
                "ILanguageService is not the same instance as LanguageService.");

            Require(
                ReferenceEquals(
                    service,
                    applicationService),
                "IApplicationService is not the same instance as LocalizationService.");

            // Verify default language.
            Require(
                languageService.CurrentLanguage ==
                LocalizationLanguages.DefaultLanguage,
                $"Unexpected default language: {languageService.CurrentLanguage}");

            // Initialize Localization through Application Service interface.
            await applicationService.Initialize();

            Require(
                service.IsInitialized,
                "LocalizationService initialization failed.");

            // Verify Russian translation.
            string actualRussianText =
                service.GetText(sharedKey);

            Require(
                actualRussianText == russianText,
                $"Russian translation mismatch for key '{sharedKey}'.");

            // Subscribe to language change event.
            int languageChangedCount = 0;
            string lastChangedLanguage = null;

            languageService.LanguageChanged += language =>
            {
                languageChangedCount++;
                lastChangedLanguage = language;
            };

            // Switch to English.
            languageService.SetLanguage("en");

            Require(
                languageService.CurrentLanguage == "en",
                "LanguageService did not switch to English.");

            Require(
                languageChangedCount == 1,
                "LanguageChanged event was not invoked exactly once.");

            Require(
                lastChangedLanguage == "en",
                "LanguageChanged event returned an unexpected language.");

            // Verify English translation.
            string actualEnglishText =
                service.GetText(sharedKey);

            Require(
                actualEnglishText == englishText,
                $"English translation mismatch for key '{sharedKey}'.");

            // Setting the same language should not invoke the event again.
            languageService.SetLanguage("en");

            Require(
                languageChangedCount == 1,
                "LanguageChanged was invoked when setting the same language.");

            // Switch back to Russian.
            languageService.SetLanguage("ru");

            Require(
                languageService.CurrentLanguage == "ru",
                "LanguageService did not switch back to Russian.");

            Require(
                languageChangedCount == 2,
                "LanguageChanged event count is incorrect after switching back.");

            Require(
                service.GetText(sharedKey) == russianText,
                "Russian translation was not restored after switching back.");

            // Dispose Localization.
            await applicationService.Dispose();

            Require(
                !service.IsInitialized,
                "LocalizationService is still initialized after Dispose.");

            Require(
                !service.TryGetText(sharedKey, out _),
                "LocalizationService returned a translation after Dispose.");

            var report = new StringBuilder();

            report.AppendLine("========================================");
            report.AppendLine("LOCALIZATION INSTALLER INTEGRATION TEST");
            report.AppendLine("========================================");
            report.AppendLine("Installer registration: SUCCESS");
            report.AppendLine("Dependency resolution: SUCCESS");
            report.AppendLine("Singleton verification: SUCCESS");
            report.AppendLine("Default language: SUCCESS");
            report.AppendLine("Service initialization: SUCCESS");
            report.AppendLine("Russian translation: SUCCESS");
            report.AppendLine("English translation: SUCCESS");
            report.AppendLine("Language switching: SUCCESS");
            report.AppendLine("LanguageChanged event: SUCCESS");
            report.AppendLine("Dispose: SUCCESS");
            report.AppendLine();

            report.AppendLine($"File: {jsonPath}");
            report.AppendLine($"Test key: {sharedKey}");
            report.AppendLine($"Russian: {russianText}");
            report.AppendLine($"English: {englishText}");
            report.AppendLine();

            report.AppendLine("========================================");
            report.AppendLine("RESULT: SUCCESS");
            report.AppendLine("========================================");

            Debug.Log(report.ToString());
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[LocalizationInstallerIntegrationTest] FAILED\n" +
                exception);

            if (service != null && service.IsInitialized)
            {
                try
                {
                    await service.Dispose();
                }
                catch (Exception disposeException)
                {
                    Debug.LogError(
                        "[LocalizationInstallerIntegrationTest] " +
                        "Cleanup failed.\n" +
                        disposeException);
                }
            }
        }
    }

    private static bool TryFindCommonTranslation(
        LocalizationJsonData data,
        string firstLanguage,
        string secondLanguage,
        out string key,
        out string firstText,
        out string secondText)
    {
        key = null;
        firstText = null;
        secondText = null;

        if (TryFindInCollection(
                data.Localization,
                data,
                firstLanguage,
                secondLanguage,
                out key,
                out firstText,
                out secondText))
        {
            return true;
        }

        return TryFindInCollection(
            data.LocalizationChoices,
            data,
            firstLanguage,
            secondLanguage,
            out key,
            out firstText,
            out secondText);
    }

    private static bool TryFindInCollection(
        System.Collections.Generic.List<LocalizationJsonEntry> entries,
        LocalizationJsonData data,
        string firstLanguage,
        string secondLanguage,
        out string key,
        out string firstText,
        out string secondText)
    {
        key = null;
        firstText = null;
        secondText = null;

        foreach (LocalizationJsonEntry entry in entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.language) ||
                string.IsNullOrWhiteSpace(entry.key))
            {
                continue;
            }

            if (!string.Equals(
                    entry.language.Trim(),
                    firstLanguage,
                    StringComparison.Ordinal))
            {
                continue;
            }

            string candidateKey = entry.key.Trim();

            LocalizationJsonEntry secondEntry =
                FindEntry(data, secondLanguage, candidateKey);

            if (secondEntry == null)
                continue;

            key = candidateKey;
            firstText = entry.text;
            secondText = secondEntry.text;

            return true;
        }

        return false;
    }

    private static LocalizationJsonEntry FindEntry(
        LocalizationJsonData data,
        string language,
        string key)
    {
        LocalizationJsonEntry entry =
            FindEntryInCollection(data.Localization, language, key);

        if (entry != null)
            return entry;

        return FindEntryInCollection(
            data.LocalizationChoices,
            language,
            key);
    }

    private static LocalizationJsonEntry FindEntryInCollection(
        System.Collections.Generic.List<LocalizationJsonEntry> entries,
        string language,
        string key)
    {
        foreach (LocalizationJsonEntry entry in entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.language) ||
                string.IsNullOrWhiteSpace(entry.key))
            {
                continue;
            }

            if (string.Equals(
                    entry.language.Trim(),
                    language,
                    StringComparison.Ordinal) &&
                string.Equals(
                    entry.key.Trim(),
                    key,
                    StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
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
