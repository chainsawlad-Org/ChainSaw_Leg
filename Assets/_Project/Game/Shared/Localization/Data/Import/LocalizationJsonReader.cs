
using System;
using System.IO;
using UnityEngine;

namespace ChainSawLeg.Game.Shared
{
    public sealed class LocalizationJsonReader
    {
        public LocalizationJsonData Read(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                Debug.LogError(
                    "Localization file path is null or empty.");

                return null;
            }

            if (!File.Exists(filePath))
            {
                Debug.LogError(
                    $"Localization file not found: {filePath}");

                return null;
            }

            try
            {
                string json = File.ReadAllText(filePath);

                if (string.IsNullOrWhiteSpace(json))
                {
                    Debug.LogError(
                        "Localization JSON file is empty.");

                    return null;
                }

                LocalizationJsonData data =
                    JsonUtility.FromJson<LocalizationJsonData>(json);

                if (data == null)
                {
                    Debug.LogError(
                        "Failed to deserialize Localization JSON.");

                    return null;
                }

                return data;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "An error occurred while reading Localization JSON.\n" +
                    exception);

                return null;
            }
        }
    }
}
