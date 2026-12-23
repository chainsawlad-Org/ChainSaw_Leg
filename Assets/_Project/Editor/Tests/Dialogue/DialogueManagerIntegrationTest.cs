
using System;
using System.Collections.Generic;
using ChainSawLeg.Composition;
using ChainSawLeg.Features.Dialogue;
using ChainSawLeg.Game.Shared;
using UnityEditor;
using UnityEngine;
using Zenject;

public static class DialogueManagerIntegrationTest
{
    [MenuItem("ChainSawLeg/Dialogue/Tests/Test Manager Integration")]
    public static void Run()
    {
        Debug.Log("========================================");
        Debug.Log("DIALOGUE MANAGER INTEGRATION TEST");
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

        // Регистрируем тестовую реализацию блокировки ввода.
        var inputBlockService = new FakeGameplayInputBlockService();

        container.Bind<IGameplayInputBlockService>()
            .FromInstance(inputBlockService);

        // Получаем DialogueManager через DI.
        IDialogueManager manager =
            container.Resolve<IDialogueManager>();

        Assert(
            manager != null,
            "Failed to resolve IDialogueManager.");

        Debug.Log("[PASS] DialogueManager dependency resolution");

        TestBackgroundAndPlayer(manager);

        TestStoryInputBlock(manager, inputBlockService);

        Assert(
            manager.ActiveSessions.Count == 0,
            "Active sessions remain after tests.");

        Debug.Log("[PASS] All manager integration tests completed");
    }

    private static void TestBackgroundAndPlayer(
        IDialogueManager manager)
    {
        Debug.Log("--- TEST: BACKGROUND AND PLAYER SESSIONS ---");

        DialogueStartResult backgroundResult = manager.TryStart(
            new DialogueSessionRequest(
                "guard_intro",
                DialogueFormat.Bubble,
                DialoguePriority.Background,
                InputBlockChannels.None));

        Assert(
            backgroundResult.Success,
            $"Background start failed: {backgroundResult.Failure}");

        DialogueSession backgroundSession = backgroundResult.Session;

        Assert(
            backgroundSession.State == DialogueSessionState.Running,
            "Background session is not Running.");

        Assert(
            backgroundSession.Participants.Count > 0,
            "Background session has no participants.");

        Assert(
            backgroundSession.BlockedInputChannels == InputBlockChannels.None,
            "Background session should not block input.");

        Debug.Log("[PASS] Background session started");

        DialogueStartResult playerResult = manager.TryStart(
            new DialogueSessionRequest(
                "guard_intro",
                DialogueFormat.Bubble,
                DialoguePriority.Player,
                InputBlockChannels.Interact));

        Assert(
            playerResult.Success,
            $"Player start failed: {playerResult.Failure}");

        DialogueSession playerSession = playerResult.Session;

        Assert(
            backgroundSession.State == DialogueSessionState.Ended,
            "Background session was not interrupted.");

        Assert(
            backgroundSession.EndReason == DialogueEndReason.Interrupted,
            "Background session has incorrect end reason.");

        Assert(
            playerSession.State == DialogueSessionState.Running,
            "Player session is not Running.");

        Assert(
            playerSession.BlockedInputChannels == InputBlockChannels.Interact,
            "Player session has incorrect blocked channels.");

        Assert(
            manager.ActiveSessions.Count == 1,
            "Expected exactly one active session.");

        Debug.Log("[PASS] Player interrupted Background session");

        manager.CancelAll();

        Assert(
            playerSession.State == DialogueSessionState.Ended,
            "Player session was not ended.");

        Assert(
            playerSession.EndReason == DialogueEndReason.Cancelled,
            "Player session has incorrect end reason.");

        Assert(
            manager.ActiveSessions.Count == 0,
            "Sessions remain after CancelAll.");

        Debug.Log("[PASS] CancelAll");
    }

    private static void TestStoryInputBlock(
        IDialogueManager manager,
        FakeGameplayInputBlockService inputBlockService)
    {
        Debug.Log("--- TEST: STORY INPUT BLOCK ---");

        DialogueStartResult result = manager.TryStart(
            new DialogueSessionRequest(
                "guard_intro",
                DialogueFormat.UI,
                DialoguePriority.Story,
                InputBlockChannels.Gameplay));

        Assert(
            result.Success,
            $"Story start failed: {result.Failure}");

        DialogueSession session = result.Session;

        Assert(
            inputBlockService.IsBlocked,
            "Story session did not block gameplay input.");

        Assert(
            session.BlockedInputChannels == InputBlockChannels.Gameplay,
            "Story session has incorrect blocked channels.");

        Debug.Log("[PASS] Story acquired gameplay input block");

        manager.CancelAll();

        Assert(
            !inputBlockService.IsBlocked,
            "Gameplay input block was not released.");

        Assert(
            inputBlockService.ActiveBlockCount == 0,
            "Input block counter was not cleared.");

        Debug.Log("[PASS] Story released gameplay input block");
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

    private sealed class FakeGameplayInputBlockService
        : IGameplayInputBlockService
    {
        private readonly List<InputBlockChannels> activeBlocks = new();

        public event Action BlockStateChanged;

        public bool IsBlocked => activeBlocks.Count > 0;

        public int ActiveBlockCount => activeBlocks.Count;

        public bool IsChannelBlocked(InputBlockChannels channels)
        {
            foreach (InputBlockChannels block in activeBlocks)
            {
                if ((block & channels) != InputBlockChannels.None)
                    return true;
            }

            return false;
        }

        public void AcquireBlock(InputBlockChannels channels)
        {
            if (channels == InputBlockChannels.None)
                return;

            activeBlocks.Add(channels);
            BlockStateChanged?.Invoke();
        }

        public void ReleaseBlock(InputBlockChannels channels)
        {
            int index = activeBlocks.LastIndexOf(channels);

            if (index < 0)
                return;

            activeBlocks.RemoveAt(index);
            BlockStateChanged?.Invoke();
        }

        public void Reset()
        {
            activeBlocks.Clear();
            BlockStateChanged?.Invoke();
        }
    }
}
