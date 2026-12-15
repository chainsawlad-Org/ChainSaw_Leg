
using UnityEditor;

public static class LocalizationGoogleSheetDownloader
{
    private const string Url =
        "https://script.google.com/macros/s/AKfycbwAoF-EQoQxoQ1-sXAcwKZDezgHkMLW8DBqNs8Q2luDHPwJZsk1_VqEsD5-mIwaiP0TCg/exec";

    private const string OutputDirectory =
        "Assets/_Project/Game/Shared/Localization/Data/Replicas";

    private const string OutputFileName =
        "Localization.json";

    [MenuItem("ChainSawLeg/Localization/Download Google Sheets")]
    public static void Download()
    {
        GoogleSheetDownloader.Download(
            Url,
            OutputDirectory,
            OutputFileName,
            "Localization data");
    }
}
