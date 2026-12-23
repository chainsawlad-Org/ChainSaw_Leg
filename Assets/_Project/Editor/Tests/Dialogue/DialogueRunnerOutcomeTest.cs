
using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Tests
{
    public static class DialogueRunnerOutcomeTest
    {
        [MenuItem("ChainSawLeg/Dialogue/Tests/Test Runner Outcomes")]
        public static void Run()
        {
            Debug.Log("========================================");
            Debug.Log("DIALOGUE RUNNER OUTCOME TEST");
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
            // Arrange: создаём контейнер.
            var container = new DiContainer();

            // Регистрируем реальные зависимости базы и Runner.
            container.Bind<DialogueJsonReader>().AsSingle();
            container.Bind<DialogueValidator>().AsSingle();
            container.Bind<DialogueBuilder>().AsSingle();
            container.Bind<DialogueImporter>().AsSingle();

            container.BindInterfacesAndSelfTo<DialogueDatabaseService>()
                .AsSingle();

            // Вместо настоящего OutcomeExecutor используем Spy.
            var spyExecutor = new SpyDialogueOutcomeExecutor();

            container.Bind<IDialogueOutcomeExecutor>()
                .FromInstance(spyExecutor);

            container.BindInterfacesAndSelfTo<DialogueRunner>()
                .AsSingle();

            // Инициализируем базу.
            var databaseService =
                container.Resolve<DialogueDatabaseService>();

            databaseService.Initialize().GetAwaiter().GetResult();

            Assert(
                databaseService.IsBuilt,
                "Dialogue database initialization failed.");

            IDialogueDatabase database =
                container.Resolve<IDialogueDatabase>();

            IDialogueRunner runner =
                container.Resolve<IDialogueRunner>();

            Assert(
                database != null,
                "IDialogueDatabase could not be resolved.");

            Assert(
                runner != null,
                "IDialogueRunner could not be resolved.");

            Debug.Log("[PASS] Test dependencies initialized");

            // Проверяем, что база содержит Outcomes.
            if (database.GetAllOutcomes().Count == 0)
            {
                Debug.LogWarning(
                    "[SKIP] Database contains no Outcomes. " +
                    "Execution tests require at least one configured Outcome.");

                return;
            }

            TestChoiceWithoutOutcome(
                runner,
                spyExecutor);

            TestChoiceWithOutcome(
                database,
                runner,
                spyExecutor);

            Debug.Log("[PASS] All Outcome tests completed");
        }

        private static void TestChoiceWithoutOutcome(
            IDialogueRunner runner,
            SpyDialogueOutcomeExecutor spy)
        {
            Debug.Log("--- TEST: CHOICE WITHOUT OUTCOME ---");

            spy.Reset();

            runner.Start("guard_intro");

            runner.Continue();
            runner.Continue();

            Assert(
                runner.State == DialogueRuntimeState.AwaitingChoice,
                "Runner should be awaiting a choice.");

            // Выбираем вариант без Outcome.
            runner.SelectChoice("guard_intro_choice_001");

            Assert(
                spy.ExecutionCount == 0,
                "Outcome executor should not be called for a choice without OutcomeId.");

            Debug.Log(
                "[PASS] Choice without Outcome does not execute anything");
        }

        private static void TestChoiceWithOutcome(
            IDialogueDatabase database,
            IDialogueRunner runner,
            SpyDialogueOutcomeExecutor spy)
        {
            Debug.Log("--- TEST: CHOICE WITH OUTCOME ---");

            // Ищем реальную Choice с OutcomeId в базе.
            Dialogue sourceDialogue = null;
            DialogueNode sourceNode = null;
            DialogueChoice sourceChoice = null;
            DialogueOutcome expectedOutcome = null;

            foreach (Dialogue dialogue in database.GetAll())
            {
                foreach (DialogueNode node in dialogue.Nodes.Values)
                {
                    foreach (DialogueChoice choice in node.Choices)
                    {
                        if (string.IsNullOrWhiteSpace(choice.OutcomeId))
                            continue;

                        if (!database.TryGetOutcome(
                            choice.OutcomeId,
                            out DialogueOutcome outcome))
                        {
                            continue;
                        }

                        sourceDialogue = dialogue;
                        sourceNode = node;
                        sourceChoice = choice;
                        expectedOutcome = outcome;

                        break;
                    }

                    if (sourceChoice != null)
                        break;
                }

                if (sourceChoice != null)
                    break;
            }

            Assert(
                sourceChoice != null,
                "No choice with a valid OutcomeId was found in the database.");

            spy.Reset();

            // Запускаем диалог, содержащий найденную Choice.
            runner.Start(sourceDialogue.Id);

            // Переходим к нужному узлу.
            while (runner.CurrentNode != sourceNode)
            {
                Assert(
                    runner.State != DialogueRuntimeState.Ended,
                    "Dialogue ended before reaching the target Choice node.");

                if (runner.State == DialogueRuntimeState.AwaitingInput)
                {
                    runner.Continue();
                    continue;
                }

                throw new InvalidOperationException(
                    $"Unexpected state while navigating to Choice node: {runner.State}");
            }

            Assert(
                runner.State == DialogueRuntimeState.AwaitingChoice,
                "Runner should be awaiting a choice.");

            // Выбираем Choice с Outcome.
            runner.SelectChoice(sourceChoice.Id);

            // Проверяем вызов исполнителя.
            Assert(
                spy.ExecutionCount == 1,
                $"Expected one Outcome execution, got {spy.ExecutionCount}.");

            Assert(
                ReferenceEquals(spy.ExecutedOutcomes[0], expectedOutcome),
                "Runner passed an unexpected Outcome to the executor.");

            Assert(
                spy.ExecutedOutcomes[0].Id == sourceChoice.OutcomeId,
                "Executed Outcome ID does not match Choice OutcomeId.");

            Debug.Log(
                $"[PASS] Outcome '{expectedOutcome.Id}' was executed");

            Debug.Log(
                $"[INFO] Source dialogue: {sourceDialogue.Id}");

            Debug.Log(
                $"[INFO] Source node: {sourceNode.Id}");

            Debug.Log(
                $"[INFO] Source choice: {sourceChoice.Id}");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(
                    $"ASSERTION FAILED: {message}");
            }
        }

        private sealed class SpyDialogueOutcomeExecutor
            : IDialogueOutcomeExecutor
        {
            public List<DialogueOutcome> ExecutedOutcomes { get; } =
                new List<DialogueOutcome>();

            public int ExecutionCount => ExecutedOutcomes.Count;

            public void Execute(DialogueOutcome outcome)
            {
                ExecutedOutcomes.Add(outcome);
            }

            public void Reset()
            {
                ExecutedOutcomes.Clear();
            }
        }
    }
}
