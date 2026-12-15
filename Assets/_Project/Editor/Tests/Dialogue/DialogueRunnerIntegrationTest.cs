
using System;
using ChainSawLeg.Composition;
using ChainSawLeg.Features.Dialogue;
using UnityEditor;
using UnityEngine;
using Zenject;

public static class DialogueRunnerIntegrationTest
{
    [MenuItem("ChainSawLeg/Dialogue/Tests/Test Runner Integration")]
    public static void Run()
    {
        Debug.Log("========================================");
        Debug.Log("DIALOGUE RUNNER INTEGRATION TEST");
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
        // Arrange: создаём отдельный DI-контейнер.
        var container = new DiContainer();

        DialogueInstaller.Install(container);

        Debug.Log("[PASS] DialogueInstaller installation");

        // Загружаем базу данных.
        var databaseService =
            container.Resolve<DialogueDatabaseService>();

        databaseService.Initialize().GetAwaiter().GetResult();

        IDialogueDatabase database =
            container.Resolve<IDialogueDatabase>();

        Assert(
            databaseService.IsBuilt,
            "Dialogue database was not initialized.");

        Assert(
            database.Contains("guard_intro"),
            "Database does not contain 'guard_intro'.");

        Debug.Log("[PASS] Dialogue database initialization");

        // Получаем Runner через DI.
        IDialogueRunner runner =
            container.Resolve<IDialogueRunner>();

        Assert(
            runner != null,
            "Failed to resolve IDialogueRunner.");

        Debug.Log("[PASS] DialogueRunner dependency resolution");

        // Проверяем ветки диалога.
        TestFirstBranch(runner);

        // Остальные тесты временно не запускаем:
        // сначала необходимо уточнить фактическую структуру guard_intro.

        Debug.Log("[PASS] Diagnostic test completed");
    }

    private static void TestFirstBranch(IDialogueRunner runner)
    {
        Debug.Log("--- TEST: FIRST CHOICE BRANCH ---");

        runner.Start("guard_intro");

        AssertNode(runner, "node_001");

        Debug.Log(
            $"[INFO] Node: {runner.CurrentNode.Id}, " +
            $"Type: {runner.CurrentNode.Type}, " +
            $"State: {runner.State}");

        runner.Continue();

        AssertNode(runner, "node_002");

        // Не предполагаем тип узла — выводим фактические данные.
        Debug.Log(
            $"[INFO] Node: {runner.CurrentNode.Id}, " +
            $"Type: {runner.CurrentNode.Type}, " +
            $"State: {runner.State}");

        if (runner.CurrentNode.Type == DialogueNodeType.Choice)
        {
            Debug.Log("[INFO] Available choices:");

            foreach (DialogueChoice choice in runner.CurrentNode.Choices)
            {
                Debug.Log(
                    $"[INFO] Choice ID: {choice.Id}, " +
                    $"NextNodeId: {choice.NextNodeId}, " +
                    $"OutcomeId: {choice.OutcomeId}");
            }
        }
    }

    private static void AssertNode(
        IDialogueRunner runner,
        string expectedNodeId)
    {
        Assert(
            runner.CurrentNode != null,
            $"Expected node '{expectedNodeId}', but CurrentNode is null.");

        Assert(
            runner.CurrentNode.Id == expectedNodeId,
            $"Expected node '{expectedNodeId}', " +
            $"but got '{runner.CurrentNode.Id}'.");

        Debug.Log(
            $"[PASS] Current node: {runner.CurrentNode.Id}");
    }

    private static void AssertState(
        IDialogueRunner runner,
        DialogueRuntimeState expectedState)
    {
        Assert(
            runner.State == expectedState,
            $"Expected state '{expectedState}', " +
            $"but got '{runner.State}'.");

        Debug.Log($"[PASS] State: {runner.State}");
    }

    private static void Assert(
        bool condition,
        string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(
                $"ASSERTION FAILED: {message}");
        }
    }
}
