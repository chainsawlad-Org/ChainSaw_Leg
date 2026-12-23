
using System;
using System.Collections.Generic;
using ChainSawLeg.Composition;
using ChainSawLeg.Features.Dialogue;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Tests
{
    public static class DialogueRunnerEventsTest
    {
        [MenuItem("ChainSawLeg/Dialogue/Tests/Test Runner Events")]
        public static void Run()
        {
            Debug.Log("========================================");
            Debug.Log("DIALOGUE RUNNER EVENTS TEST");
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
            // Arrange
            var container = new DiContainer();

            DialogueInstaller.Install(container);

            DialogueDatabaseService databaseService =
                container.Resolve<DialogueDatabaseService>();

            databaseService.Initialize().GetAwaiter().GetResult();

            Assert(
                databaseService.IsBuilt,
                "Dialogue database initialization failed.");

            IDialogueDatabase database =
                container.Resolve<IDialogueDatabase>();

            IDialogueRunner runner =
                container.Resolve<IDialogueRunner>();

            Dialogue dialogue =
                database.GetDialogue("guard_intro");

            Assert(dialogue != null, "guard_intro was not found.");

            var eventLog = new List<string>();
            var changedNodes = new List<string>();

            Dialogue startedDialogue = null;
            Dialogue endedDialogue = null;

            runner.DialogueStarted += dialogueData =>
            {
                startedDialogue = dialogueData;
                eventLog.Add($"Started:{dialogueData.Id}");

                Debug.Log(
                    $"[EVENT] DialogueStarted: {dialogueData.Id}");
            };

            runner.NodeChanged += node =>
            {
                changedNodes.Add(node.Id);
                eventLog.Add($"NodeChanged:{node.Id}");

                Debug.Log(
                    $"[EVENT] NodeChanged: {node.Id}");
            };

            runner.DialogueEnded += dialogueData =>
            {
                endedDialogue = dialogueData;
                eventLog.Add($"Ended:{dialogueData.Id}");

                Debug.Log(
                    $"[EVENT] DialogueEnded: {dialogueData.Id}");
            };

            // Act: запускаем диалог.
            runner.Start("guard_intro");

            Assert(
                runner.CurrentNode != null,
                "Start did not enter the start node.");

            // Доходим до первой Choice.
            AdvanceToChoice(runner);

            Assert(
                ContainsChoice(
                    runner.CurrentNode,
                    "guard_intro_choice_001"),
                "Choice 'guard_intro_choice_001' was not found.");

            // Выбираем конкретную Choice для проверки.
            runner.SelectChoice("guard_intro_choice_001");

            // Проходим оставшуюся ветку,
            // обрабатывая все последующие Choice.
            AdvanceToEnd(runner, changedNodes);

            // Assert: DialogueStarted.
            Assert(
                startedDialogue != null &&
                startedDialogue.Id == "guard_intro",
                "DialogueStarted was not invoked correctly.");

            Debug.Log("[PASS] DialogueStarted");

            // Assert: NodeChanged.
            Assert(
                changedNodes.Count > 0,
                "No NodeChanged events were received.");

            Assert(
                changedNodes[0] == dialogue.StartNodeId,
                "First NodeChanged event does not match start node.");

            Debug.Log(
                $"[PASS] NodeChanged: {changedNodes.Count} events");

            ValidateNodeSequence(dialogue, changedNodes);

            Debug.Log(
                "[PASS] NodeChanged sequence follows dialogue graph");

            // Assert: DialogueEnded.
            Assert(
                endedDialogue != null &&
                endedDialogue.Id == "guard_intro",
                "DialogueEnded was not invoked correctly.");

            Assert(
                runner.State == DialogueRuntimeState.Ended,
                $"Expected Ended, got '{runner.State}'.");

            Assert(
                runner.CurrentDialogue == null,
                "CurrentDialogue should be null after ending.");

            Assert(
                runner.CurrentNode == null,
                "CurrentNode should be null after ending.");

            Debug.Log("[PASS] DialogueEnded and final state");

            // Assert: порядок событий.
            Assert(
                eventLog.Count == changedNodes.Count + 2,
                "Unexpected total event count.");

            Assert(
                eventLog[0] == "Started:guard_intro",
                "DialogueStarted should be the first event.");

            Assert(
                eventLog[eventLog.Count - 1] == "Ended:guard_intro",
                "DialogueEnded should be the last event.");

            Debug.Log("[PASS] Complete event order");
        }

        private static void AdvanceToChoice(IDialogueRunner runner)
        {
            int safetyCounter = 0;
            const int maxSteps = 100;

            while (runner.State == DialogueRuntimeState.AwaitingInput)
            {
                runner.Continue();

                safetyCounter++;

                Assert(
                    safetyCounter <= maxSteps,
                    "Too many transitions while searching for Choice.");
            }

            Assert(
                runner.State == DialogueRuntimeState.AwaitingChoice,
                $"Expected AwaitingChoice, got '{runner.State}'.");
        }

        private static void AdvanceToEnd(
            IDialogueRunner runner,
            IReadOnlyList<string> visitedNodes)
        {
            var visited = new HashSet<string>(visitedNodes);

            int safetyCounter = 0;
            const int maxSteps = 100;

            while (runner.State != DialogueRuntimeState.Ended)
            {
                safetyCounter++;

                Assert(
                    safetyCounter <= maxSteps,
                    "Dialogue did not finish within the step limit.");

                switch (runner.State)
                {
                    case DialogueRuntimeState.AwaitingInput:
                        {
                            runner.Continue();

                            if (runner.CurrentNode != null)
                                visited.Add(runner.CurrentNode.Id);

                            break;
                        }

                    case DialogueRuntimeState.AwaitingChoice:
                        {
                            DialogueChoice selectedChoice =
                                FindNextChoice(runner.CurrentNode, visited);

                            Assert(
                                selectedChoice != null,
                                $"No unvisited choice available in node '{runner.CurrentNode.Id}'.");

                            Debug.Log(
                                $"[TEST] Selecting choice: {selectedChoice.Id}");

                            runner.SelectChoice(selectedChoice.Id);

                            if (runner.CurrentNode != null)
                                visited.Add(runner.CurrentNode.Id);

                            break;
                        }

                    default:
                        throw new InvalidOperationException(
                            $"Unexpected dialogue state: {runner.State}");
                }
            }
        }

        private static DialogueChoice FindNextChoice(
            DialogueNode node,
            HashSet<string> visited)
        {
            if (node == null || node.Choices == null)
                return null;

            // Сначала предпочитаем вариант,
            // который непосредственно завершает диалог.
            foreach (DialogueChoice choice in node.Choices)
            {
                if (string.IsNullOrWhiteSpace(choice.NextNodeId))
                    return choice;
            }

            // Иначе выбираем переход к ещё не посещённому узлу.
            foreach (DialogueChoice choice in node.Choices)
            {
                if (!string.IsNullOrWhiteSpace(choice.NextNodeId) &&
                    !visited.Contains(choice.NextNodeId))
                {
                    return choice;
                }
            }

            return null;
        }

        private static bool ContainsChoice(
            DialogueNode node,
            string choiceId)
        {
            if (node?.Choices == null)
                return false;

            foreach (DialogueChoice choice in node.Choices)
            {
                if (choice.Id == choiceId)
                    return true;
            }

            return false;
        }

        private static void ValidateNodeSequence(
            Dialogue dialogue,
            IReadOnlyList<string> nodeIds)
        {
            Assert(
                nodeIds.Count > 0,
                "Node sequence is empty.");

            for (int i = 0; i < nodeIds.Count - 1; i++)
            {
                Assert(
                    dialogue.TryGetNode(
                        nodeIds[i],
                        out DialogueNode currentNode),
                    $"Node '{nodeIds[i]}' does not exist.");

                string nextNodeId = nodeIds[i + 1];
                bool validTransition = false;

                if (currentNode.Type == DialogueNodeType.Line)
                {
                    validTransition =
                        currentNode.NextNodeId == nextNodeId;
                }
                else if (currentNode.Type == DialogueNodeType.Choice)
                {
                    foreach (DialogueChoice choice in currentNode.Choices)
                    {
                        if (choice.NextNodeId == nextNodeId)
                        {
                            validTransition = true;
                            break;
                        }
                    }
                }

                Assert(
                    validTransition,
                    $"Invalid transition: '{nodeIds[i]}' -> '{nextNodeId}'.");
            }

            Assert(
                dialogue.TryGetNode(
                    nodeIds[nodeIds.Count - 1],
                    out DialogueNode lastNode),
                $"Last node '{nodeIds[nodeIds.Count - 1]}' does not exist.");

            bool canEndFromLastNode =
                lastNode.Type == DialogueNodeType.Line &&
                string.IsNullOrWhiteSpace(lastNode.NextNodeId);

            if (lastNode.Type == DialogueNodeType.Choice)
            {
                foreach (DialogueChoice choice in lastNode.Choices)
                {
                    if (string.IsNullOrWhiteSpace(choice.NextNodeId))
                    {
                        canEndFromLastNode = true;
                        break;
                    }
                }
            }

            Assert(
                canEndFromLastNode,
                $"Last node '{lastNode.Id}' cannot end the dialogue.");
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
