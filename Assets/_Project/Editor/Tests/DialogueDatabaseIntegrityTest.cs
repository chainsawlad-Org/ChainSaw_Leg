
using System;
using ChainSawLeg.Composition;
using ChainSawLeg.Features.Dialogue;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Tests
{
    public static class DialogueDatabaseIntegrityTest
    {
        [MenuItem("ChainSawLeg/Dialogue/Tests/Test Database Integrity")]
        public static void Run()
        {
            Debug.Log("========================================");
            Debug.Log("DIALOGUE DATABASE INTEGRITY TEST");
            Debug.Log("========================================");

            try
            {
                RunTest();

                Debug.Log("========================================");
                Debug.Log("RESULT: SUCCESS");
                Debug.Log("========================================");
            }
            catch (Exception exception)
            {
                Debug.LogError("========================================");
                Debug.LogError("RESULT: FAILED");
                Debug.LogError(exception);
                Debug.LogError("========================================");
            }
        }

        private static void RunTest()
        {
            var container = new DiContainer();

            DialogueInstaller.Install(container);

            var service =
                container.Resolve<DialogueDatabaseService>();

            service.Initialize().GetAwaiter().GetResult();

            Assert(
                service.IsBuilt,
                "Dialogue database was not built.");

            IDialogueDatabase database =
                container.Resolve<IDialogueDatabase>();

            int dialogueCount = 0;
            int nodeCount = 0;
            int choiceCount = 0;
            int choicesWithoutOutcome = 0;
            int choicesWithOutcome = 0;

            foreach (Dialogue dialogue in database.GetAll())
            {
                dialogueCount++;

                Assert(
                    dialogue.TryGetNode(
                        dialogue.StartNodeId,
                        out _),
                    $"Missing start node in dialogue '{dialogue.Id}'.");

                foreach (DialogueNode node in dialogue.Nodes.Values)
                {
                    nodeCount++;

                    if (node.Type == DialogueNodeType.Line)
                    {
                        if (!string.IsNullOrWhiteSpace(node.NextNodeId))
                        {
                            Assert(
                                dialogue.TryGetNode(
                                    node.NextNodeId,
                                    out _),
                                $"Invalid next node '{node.NextNodeId}' " +
                                $"in '{dialogue.Id}/{node.Id}'.");
                        }
                    }

                    foreach (DialogueChoice choice in node.Choices)
                    {
                        choiceCount++;

                        if (!string.IsNullOrWhiteSpace(choice.NextNodeId))
                        {
                            Assert(
                                dialogue.TryGetNode(
                                    choice.NextNodeId,
                                    out _),
                                $"Invalid choice target '{choice.NextNodeId}' " +
                                $"in '{dialogue.Id}/{node.Id}/{choice.Id}'.");
                        }

                        if (string.IsNullOrWhiteSpace(choice.OutcomeId))
                        {
                            choicesWithoutOutcome++;
                            continue;
                        }

                        choicesWithOutcome++;

                        Assert(
                            database.TryGetOutcome(
                                choice.OutcomeId,
                                out _),
                            $"Missing Outcome '{choice.OutcomeId}' " +
                            $"referenced by choice '{choice.Id}'.");
                    }
                }
            }

            int outcomeCount = database.GetAllOutcomes().Count;

            Debug.Log(
                "[PASS] All dialogue references are valid.");

            Debug.Log(
                "[PASS] All choice Outcome references are valid.");

            Debug.Log(
                "[INFO] Choices without Outcome: " +
                choicesWithoutOutcome);

            Debug.Log(
                "[INFO] Choices with Outcome: " +
                choicesWithOutcome);

            Debug.Log(
                "[INFO] Total Outcomes: " +
                outcomeCount);

            Debug.Log(
                "[INFO] Dialogues: " + dialogueCount +
                ", Nodes: " + nodeCount +
                ", Choices: " + choiceCount);

            Assert(
                outcomeCount >= 0,
                "Outcome count cannot be negative.");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(
                    $"ASSERTION FAILED: {message}");
            }
        }
    }
}
