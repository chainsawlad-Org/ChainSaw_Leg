
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public static class GoogleSheetDownloader
{
    public static void Download(
        string url,
        string outputDirectory,
        string outputFileName,
        string dataName)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            Debug.LogError(
                $"Cannot download {dataName}: URL is empty.");

            return;
        }

        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            Debug.LogError(
                $"Cannot download {dataName}: output directory is empty.");

            return;
        }

        if (string.IsNullOrWhiteSpace(outputFileName))
        {
            Debug.LogError(
                $"Cannot download {dataName}: output file name is empty.");

            return;
        }

        Debug.Log(
            $"Downloading {dataName} from Google Sheets...");

        UnityWebRequest request =
            UnityWebRequest.Get(url);

        UnityWebRequestAsyncOperation operation =
            request.SendWebRequest();

        operation.completed += _ =>
        {
            try
            {
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError(
                        $"Failed to download {dataName}.\n" +
                        $"Error: {request.error}\n" +
                        $"URL: {url}");

                    return;
                }

                SaveJson(
                    request.downloadHandler.text,
                    outputDirectory,
                    outputFileName);

                Debug.Log(
                    $"{dataName} downloaded successfully.\n" +
                    $"Saved to: {outputDirectory}/{outputFileName}");
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"An error occurred while processing {dataName}.\n" +
                    exception);
            }
            finally
            {
                request.Dispose();
            }
        };
    }

    private static void SaveJson(
        string json,
        string outputDirectory,
        string outputFileName)
    {
        string absoluteDirectory =
            Path.GetFullPath(outputDirectory);

        Directory.CreateDirectory(absoluteDirectory);

        string assetPath =
            Path.Combine(outputDirectory, outputFileName);

        File.WriteAllText(assetPath, json);

        AssetDatabase.Refresh();
    }
}
