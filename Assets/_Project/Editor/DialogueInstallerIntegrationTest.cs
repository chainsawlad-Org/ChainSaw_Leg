
using System;
using System.IO;
using System.Text;
using ChainSawLeg.Composition;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;
using UnityEditor;
using UnityEngine;
using Zenject;

public static class DialogueInstallerIntegrationTest
{
    private const string JsonRelativePath =
        "_Project/Game/Features/Dialogue/Scripts/Data/Replicas/University.json";

    [MenuItem("ChainSawLeg/Dialogue/Tests/Test Installer Integration")]
    public static async void RunTest()
    {
        try
        {
            string jsonPath = Path.Combine(
                Application.dataPath,
                JsonRelativePath);

            Require(
                File.Exists(jsonPath),
                $"JSON file not found: {jsonPath}");

            var container = new DiContainer();

            DialogueInstaller.Install(container);

            // Resolve dependencies.
            DialogueImporter importer =
                container.Resolve<DialogueImporter>();

            DialogueDatabaseService service =
                container.Resolve<DialogueDatabaseService>();

            IDialogueDatabase database =
                container.Resolve<IDialogueDatabase>();

            IApplicationService applicationService =
                container.Resolve<IApplicationService>();

            IDialogueRunner runner =
                container.Resolve<IDialogueRunner>();

            IDialogueOutcomeExecutor outcomeExecutor =
                container.Resolve<IDialogueOutcomeExecutor>();

            Require(importer != null,
                "DialogueImporter could not be resolved.");

            Require(service != null,
                "DialogueDatabaseService could not be resolved.");

            Require(database != null,
                "IDialogueDatabase could not be resolved.");

            Require(applicationService != null,
                "IApplicationService could not be resolved.");

            Require(runner != null,
                "IDialogueRunner could not be resolved.");

            Require(outcomeExecutor != null,
                "IDialogueOutcomeExecutor could not be resolved.");

            // Verify that interfaces resolve the same singleton instances.
            Require(
                ReferenceEquals(service, database),
                "IDialogueDatabase is not the same instance as DialogueDatabaseService.");

            Require(
                ReferenceEquals(service, applicationService),
                "IApplicationService is not the same instance as DialogueDatabaseService.");

            // Initialize database.
            await service.Initialize();

            Require(
                service.IsBuilt,
                "Dialogue database initialization failed.");

            // Verify known dialogues.
            string[] expectedDialogueIds =
            {
                "guard_intro",
                "toilet_wars_intro",
                "guard_exitTUR",
                "guard_exitGUARD",
                "robotkill_MakandEndy",
                "robotkill_MakandEndy2",
                "robotkill_EL",
                "robotkill_MakandEndy4",
                "robotkill_EL2",
                "ksu_stolovaya",
                "ksu_stolovaya1",
                "vastupl_1",
                "vastupl_2",
                "vastupl_3",
                "chad_2_floor_post_exam",
                "Roks_1",
                "Roks_2",
                "Roks_3",
                "Roks_4",
                "Roks_5"
            };

            var report = new StringBuilder();

            report.AppendLine("========================================");
            report.AppendLine("DIALOGUE INSTALLER INTEGRATION TEST");
            report.AppendLine("========================================");
            report.AppendLine("Installer registration: SUCCESS");
            report.AppendLine("Dependency resolution: SUCCESS");
            report.AppendLine("Database initialization: SUCCESS");
            report.AppendLine();

            foreach (string dialogueId in expectedDialogueIds)
            {
                Require(
                    database.TryGetDialogue(
                        dialogueId,
                        out Dialogue dialogue),
                    $"Dialogue not found: {dialogueId}");

                Require(
                    dialogue.TryGetNode(
                        dialogue.StartNodeId,
                        out DialogueNode startNode),
                    $"Start node not found: {dialogueId}/{dialogue.StartNodeId}");

                report.AppendLine($"Dialogue: {dialogue.Id}");
                report.AppendLine($"  Title: {dialogue.Title}");
                report.AppendLine($"  Start node: {dialogue.StartNodeId}");
                report.AppendLine($"  Start node type: {startNode.Type}");
                report.AppendLine($"  Nodes: {dialogue.Nodes.Count}");
                report.AppendLine();
            }

            report.AppendLine(
                $"Total dialogues: {database.GetAll().Count}");

            report.AppendLine(
                $"Total outcomes: {database.GetAllOutcomes().Count}");

            report.AppendLine("========================================");
            report.AppendLine("RESULT: SUCCESS");
            report.AppendLine("========================================");

            Debug.Log(report.ToString());
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[DialogueInstallerIntegrationTest] FAILED\n" +
                exception);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
