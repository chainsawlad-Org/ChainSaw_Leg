
using UnityEditor;

public static class DialogueGoogleSheetDownloader
{
    private const string Url =
        "https://script.google.com/macros/s/AKfycbw5sQTzFxrVI1Nz6E4RFCyPQOwYm5OEMtExr3xFE-OuKASZNWyj6Lze34jtMpaHC8CrtA/exec";

    private const string OutputDirectory =
        "Assets/_Project/Game/Features/Dialogue/Scripts/Data/Replicas";

    private const string OutputFileName =
        "University.json";

    [MenuItem("ChainSawLeg/Dialogue/Download Google Sheets")]
    public static void Download()
    {
        GoogleSheetDownloader.Download(
            Url,
            OutputDirectory,
            OutputFileName,
            "Dialogue data");
    }
}
