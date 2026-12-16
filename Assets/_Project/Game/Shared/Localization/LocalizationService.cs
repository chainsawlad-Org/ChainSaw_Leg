
using System;
using System.IO;
using ChainSawLeg.Game.Shared;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LocalizationService : ApplicationServiceBase, ILocalizationService
    {
        private const string RelativeJsonPath =
            "_Project/Game/Shared/Localization/Data/Replicas/Localization.json";

        private readonly LocalizationImporter importer;
        private readonly ILanguageService languageService;

        private LocalizationDatabase database;

        public bool IsInitialized { get; private set; }

        public LocalizationService(
            LocalizationImporter importer,
            ILanguageService languageService)
        {
            this.importer = importer;
            this.languageService = languageService;
        }

        public override UniTask Initialize()
        {
            IsInitialized = false;
            database = null;

            string jsonPath = Path.Combine(
                Application.dataPath,
                RelativeJsonPath);

            if (!File.Exists(jsonPath))
            {
                throw new FileNotFoundException(
                    "[LocalizationService] Localization JSON file not found.",
                    jsonPath);
            }

            LocalizationDatabase newDatabase =
                importer.Import(jsonPath);

            if (newDatabase == null)
            {
                throw new InvalidOperationException(
                    "[LocalizationService] Failed to import localization data.");
            }

            database = newDatabase;
            IsInitialized = true;

            Debug.Log(
                "[LocalizationService] Successfully initialized. " +
                $"Current language: {languageService.CurrentLanguage}");

            return UniTask.CompletedTask;
        }

        public string GetText(string key)
        {
            if (!TryGetText(key, out string text))
            {
                if (!IsInitialized)
                {
                    throw new InvalidOperationException(
                        "[LocalizationService] Service is not initialized.");
                }

                throw new InvalidOperationException(
                    $"[LocalizationService] Translation not found. " +
                    $"Language: '{languageService.CurrentLanguage}', " +
                    $"Key: '{key}'.");
            }

            return text;
        }

        public bool TryGetText(string key, out string text)
        {
            text = null;

            if (!IsInitialized || database == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            return database.TryGetText(
                languageService.CurrentLanguage,
                key,
                out text);
        }

        public override UniTask Dispose()
        {
            database = null;
            IsInitialized = false;

            return UniTask.CompletedTask;
        }
    }
}
