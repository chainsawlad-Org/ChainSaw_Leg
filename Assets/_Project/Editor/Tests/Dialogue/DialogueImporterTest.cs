
using System.IO;
using System.Text;
using ChainSawLeg.Features.Dialogue;
using UnityEditor;
using UnityEngine;

public static class DialogueImporterTest
{
    private const string JsonRelativePath =
        "_Project/Game/Features/Dialogue/Scripts/Data/Replicas/University.json";

    [MenuItem("ChainSawLeg/Dialogue/Tests/Test Importer")]
    public static void TestImporter()
    {
        string jsonPath = Path.Combine(
            Application.dataPath,
            JsonRelativePath);

        if (!File.Exists(jsonPath))
        {
            Debug.LogError(
                "[DialogueImporterTest] JSON file not found.\n" +
                $"Expected path: {jsonPath}");

            return;
        }

        DialogueImporter importer = new DialogueImporter(
            new DialogueJsonReader(),
            new DialogueValidator(),
            new DialogueBuilder());

        DialogueBuildResult result = importer.Import(jsonPath);

        if (result == null)
        {
            Debug.LogError(
                "[DialogueImporterTest] Import failed. " +
                "Check the errors above.");

            return;
        }

        StringBuilder report = new StringBuilder();

        report.AppendLine("==================================");
        report.AppendLine("DIALOGUE IMPORT TEST: SUCCESS");
        report.AppendLine("==================================");
        report.AppendLine($"File: {jsonPath}");
        report.AppendLine($"Dialogues: {result.Dialogues.Count}");
        report.AppendLine($"Outcomes: {result.Outcomes.Count}");
        report.AppendLine();

        int totalNodes = 0;
        int totalChoices = 0;
        int totalActions = 0;

        foreach (Dialogue dialogue in result.Dialogues)
        {
            report.AppendLine($"Dialogue: {dialogue.Id}");
            report.AppendLine($"Title: {dialogue.Title}");
            report.AppendLine($"Start node: {dialogue.StartNodeId}");
            report.AppendLine($"Nodes: {dialogue.Nodes.Count}");

            totalNodes += dialogue.Nodes.Count;

            foreach (DialogueNode node in dialogue.Nodes.Values)
            {
                report.AppendLine($"  [{node.Id}] {node.Type}");
                report.AppendLine($"      Speaker: {node.SpeakerId}");
                report.AppendLine($"      Text key: {node.TextKey}");

                if (!string.IsNullOrWhiteSpace(node.NextNodeId))
                {
                    report.AppendLine(
                        $"      Next node: {node.NextNodeId}");
                }

                foreach (DialogueChoice choice in node.Choices)
                {
                    report.AppendLine(
                        $"      Choice: [{choice.Id}] {choice.TextKey}");

                    report.AppendLine(
                        $"          Next node: {choice.NextNodeId}");

                    report.AppendLine(
                        $"          Outcome: {choice.OutcomeId}");

                    totalChoices++;
                }
            }

            report.AppendLine();
        }

        report.AppendLine("----------------------------------");
        report.AppendLine("OUTCOMES");
        report.AppendLine("----------------------------------");

        foreach (var pair in result.Outcomes)
        {
            DialogueOutcome outcome = pair.Value;

            report.AppendLine($"Outcome: {outcome.Id}");
            report.AppendLine($"  Actions: {outcome.Actions.Count}");

            foreach (DialogueOutcomeAction action in outcome.Actions)
            {
                report.AppendLine(
                    $"      Action: {action.ActionType}");

                report.AppendLine(
                    $"      Target: {action.TargetId}");

                totalActions++;
            }

            report.AppendLine();
        }

        report.AppendLine("==================================");
        report.AppendLine("SUMMARY");
        report.AppendLine("==================================");
        report.AppendLine($"Total dialogues: {result.Dialogues.Count}");
        report.AppendLine($"Total nodes: {totalNodes}");
        report.AppendLine($"Total choices: {totalChoices}");
        report.AppendLine($"Total outcomes: {result.Outcomes.Count}");
        report.AppendLine($"Total outcome actions: {totalActions}");
        report.AppendLine("==================================");

        Debug.Log(report.ToString());
    }
}
