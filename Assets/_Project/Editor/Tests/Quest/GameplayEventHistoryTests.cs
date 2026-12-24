
using System;
using System.Text;
using System.Collections.Generic;
using ChainSawLeg.Game.Shared;
using UnityEditor;
using UnityEngine;

public static class GameplayEventHistoryIntegrationTest
{
    private const string FirstEventType = "test.first";
    private const string SecondEventType = "test.second";

    [MenuItem("ChainSawLeg/Gameplay Events/Tests/Test Event History")]
    public static void RunTests()
    {
        StringBuilder report = new StringBuilder();
        int passed = 0;
        int failed = 0;

        report.AppendLine("========================================");
        report.AppendLine("GAMEPLAY EVENT HISTORY INTEGRATION TEST");
        report.AppendLine("========================================");

        RunTest(
            "Empty History",
            TestEmptyHistory,
            report, ref passed, ref failed);

        RunTest(
            "Sequential Event Recording",
            TestSequentialEventRecording,
            report, ref passed, ref failed);

        RunTest(
            "EventType Filtering",
            TestEventTypeFiltering,
            report, ref passed, ref failed);

        RunTest(
            "Events Before And After Cursor",
            TestEventsBeforeAndAfterCursor,
            report, ref passed, ref failed);

        RunTest(
            "Incompatible Data Type",
            TestIncompatibleDataType,
            report, ref passed, ref failed);

        RunTest(
            "Cursor Invalidated After Clear",
            TestCursorAfterClear,
            report, ref passed, ref failed);

        RunTest(
            "Event Order Preservation",
            TestEventOrderPreservation,
            report, ref passed, ref failed);

        report.AppendLine();
        report.AppendLine("========================================");
        report.AppendLine(
            failed == 0
                ? $"RESULT: ALL {passed} TESTS PASSED"
                : $"RESULT: {failed} TEST(S) FAILED");
        report.AppendLine("========================================");

        if (failed == 0)
            Debug.Log(report.ToString());
        else
            Debug.LogError(report.ToString());
    }

    private static void RunTest(
        string testName,
        Action test,
        StringBuilder report,
        ref int passed,
        ref int failed)
    {
        try
        {
            test();
            passed++;

            report.AppendLine();
            report.AppendLine($"[PASS] {testName}");
        }
        catch (Exception exception)
        {
            failed++;

            report.AppendLine();
            report.AppendLine($"[FAIL] {testName}");
            report.AppendLine(exception.ToString());
        }
    }

    // =========================================================
    // TEST 1
    // Empty History
    // =========================================================

    private static void TestEmptyHistory()
    {
        GameplayEventHistory history =
            new GameplayEventHistory();

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        IReadOnlyList<GameplayEvent<int>> before =
            history.GetEventsBefore<int>(
                FirstEventType,
                cursor);

        IReadOnlyList<GameplayEvent<int>> after =
            history.GetEventsAfter<int>(
                FirstEventType,
                cursor);

        Require(before.Count == 0,
            "Empty history should contain no events before Cursor.");

        Require(after.Count == 0,
            "Empty history should contain no events after Cursor.");
    }

    // =========================================================
    // TEST 2
    // Sequential Event Recording
    // =========================================================

    private static void TestSequentialEventRecording()
    {
        GameplayEventHistory history =
            new GameplayEventHistory();

        history.Append(CreateEvent(
            "event_1",
            FirstEventType,
            10));

        history.Append(CreateEvent(
            "event_2",
            FirstEventType,
            20));

        history.Append(CreateEvent(
            "event_3",
            FirstEventType,
            30));

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        IReadOnlyList<GameplayEvent<int>> events =
            history.GetEventsBefore<int>(
                FirstEventType,
                cursor);

        Require(events.Count == 3,
            "History should contain exactly three events.");

        Require(events[0].Data == 10,
            "First event should contain data 10.");

        Require(events[1].Data == 20,
            "Second event should contain data 20.");

        Require(events[2].Data == 30,
            "Third event should contain data 30.");
    }

    // =========================================================
    // TEST 3
    // EventType Filtering
    // =========================================================

    private static void TestEventTypeFiltering()
    {
        GameplayEventHistory history =
            new GameplayEventHistory();

        history.Append(CreateEvent(
            "event_1",
            FirstEventType,
            10));

        history.Append(CreateEvent(
            "event_2",
            SecondEventType,
            20));

        history.Append(CreateEvent(
            "event_3",
            FirstEventType,
            30));

        history.Append(CreateEvent(
            "event_4",
            SecondEventType,
            40));

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        IReadOnlyList<GameplayEvent<int>> firstEvents =
            history.GetEventsBefore<int>(
                FirstEventType,
                cursor);

        IReadOnlyList<GameplayEvent<int>> secondEvents =
            history.GetEventsBefore<int>(
                SecondEventType,
                cursor);

        Require(firstEvents.Count == 2,
            "First EventType should return exactly two events.");

        Require(secondEvents.Count == 2,
            "Second EventType should return exactly two events.");

        Require(firstEvents[0].Data == 10 &&
                firstEvents[1].Data == 30,
            "First EventType should return only its matching events.");

        Require(secondEvents[0].Data == 20 &&
                secondEvents[1].Data == 40,
            "Second EventType should return only its matching events.");
    }

    // =========================================================
    // TEST 4
    // Events Before And After Cursor
    // =========================================================

    private static void TestEventsBeforeAndAfterCursor()
    {
        GameplayEventHistory history =
            new GameplayEventHistory();

        history.Append(CreateEvent(
            "event_1",
            FirstEventType,
            10));

        history.Append(CreateEvent(
            "event_2",
            FirstEventType,
            20));

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        history.Append(CreateEvent(
            "event_3",
            FirstEventType,
            30));

        history.Append(CreateEvent(
            "event_4",
            FirstEventType,
            40));

        IReadOnlyList<GameplayEvent<int>> before =
            history.GetEventsBefore<int>(
                FirstEventType,
                cursor);

        IReadOnlyList<GameplayEvent<int>> after =
            history.GetEventsAfter<int>(
                FirstEventType,
                cursor);

        Require(before.Count == 2,
            "Cursor should return two events before its position.");

        Require(after.Count == 2,
            "Cursor should return two events after its position.");

        Require(before[0].Data == 10 &&
                before[1].Data == 20,
            "Events before Cursor should be the first two events.");

        Require(after[0].Data == 30 &&
                after[1].Data == 40,
            "Events after Cursor should be the last two events.");
    }

    // =========================================================
    // TEST 5
    // Incompatible Data Type
    // =========================================================

    private static void TestIncompatibleDataType()
    {
        GameplayEventHistory history =
            new GameplayEventHistory();

        history.Append(CreateEvent(
            "event_1",
            FirstEventType,
            10));

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        bool exceptionThrown = false;

        try
        {
            history.GetEventsBefore<string>(
                FirstEventType,
                cursor);
        }
        catch (InvalidOperationException)
        {
            exceptionThrown = true;
        }

        Require(exceptionThrown,
            "Requesting an incompatible Data type should throw InvalidOperationException.");
    }

    // =========================================================
    // TEST 6
    // Cursor Invalidated After Clear
    // =========================================================

    private static void TestCursorAfterClear()
    {
        GameplayEventHistory history =
            new GameplayEventHistory();

        history.Append(CreateEvent(
            "event_1",
            FirstEventType,
            10));

        GameplayEventHistoryCursor oldCursor =
            history.CaptureCursor();

        history.Clear();

        bool beforeExceptionThrown = false;

        try
        {
            history.GetEventsBefore<int>(
                FirstEventType,
                oldCursor);
        }
        catch (InvalidOperationException)
        {
            beforeExceptionThrown = true;
        }

        Require(beforeExceptionThrown,
            "Old Cursor should be invalid after Clear().");

        bool afterExceptionThrown = false;

        try
        {
            history.GetEventsAfter<int>(
                FirstEventType,
                oldCursor);
        }
        catch (InvalidOperationException)
        {
            afterExceptionThrown = true;
        }

        Require(afterExceptionThrown,
            "Old Cursor should also be invalid for GetEventsAfter().");

        GameplayEventHistoryCursor newCursor =
            history.CaptureCursor();

        IReadOnlyList<GameplayEvent<int>> events =
            history.GetEventsBefore<int>(
                FirstEventType,
                newCursor);

        Require(events.Count == 0,
            "History should be empty after Clear().");

        history.Append(CreateEvent(
            "event_2",
            FirstEventType,
            20));

        IReadOnlyList<GameplayEvent<int>> newEvents =
            history.GetEventsBefore<int>(
                FirstEventType,
                history.CaptureCursor());

        Require(newEvents.Count == 1 &&
                newEvents[0].Data == 20,
            "History should accept new events after Clear().");
    }

    // =========================================================
    // TEST 7
    // Event Order Preservation
    // =========================================================

    private static void TestEventOrderPreservation()
    {
        GameplayEventHistory history =
            new GameplayEventHistory();

        history.Append(CreateEvent(
            "event_1",
            FirstEventType,
            10));

        history.Append(CreateEvent(
            "event_2",
            SecondEventType,
            20));

        history.Append(CreateEvent(
            "event_3",
            FirstEventType,
            30));

        history.Append(CreateEvent(
            "event_4",
            SecondEventType,
            40));

        history.Append(CreateEvent(
            "event_5",
            FirstEventType,
            50));

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        IReadOnlyList<GameplayEvent<int>> firstEvents =
            history.GetEventsBefore<int>(
                FirstEventType,
                cursor);

        IReadOnlyList<GameplayEvent<int>> secondEvents =
            history.GetEventsBefore<int>(
                SecondEventType,
                cursor);

        Require(firstEvents.Count == 3,
            "First EventType should contain three events.");

        Require(secondEvents.Count == 2,
            "Second EventType should contain two events.");

        RequireSequence(
            new[] { 10, 30, 50 },
            GetDataValues(firstEvents),
            "First EventType order should be preserved.");

        RequireSequence(
            new[] { 20, 40 },
            GetDataValues(secondEvents),
            "Second EventType order should be preserved.");

        RequireSequence(
            new[] { "event_1", "event_3", "event_5" },
            GetEventIds(firstEvents),
            "First EventType EventId order should be preserved.");

        RequireSequence(
            new[] { "event_2", "event_4" },
            GetEventIds(secondEvents),
            "Second EventType EventId order should be preserved.");
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static GameplayEvent<int> CreateEvent(
        string eventId,
        string eventType,
        int data)
    {
        return new GameplayEvent<int>(
            eventId,
            eventType,
            DateTimeOffset.UtcNow,
            "test_source",
            data);
    }

    private static int[] GetDataValues(
        IReadOnlyList<GameplayEvent<int>> events)
    {
        int[] result = new int[events.Count];

        for (int i = 0; i < events.Count; i++)
            result[i] = events[i].Data;

        return result;
    }

    private static string[] GetEventIds(
        IReadOnlyList<GameplayEvent<int>> events)
    {
        string[] result = new string[events.Count];

        for (int i = 0; i < events.Count; i++)
            result[i] = events[i].EventId;

        return result;
    }

    private static void RequireSequence<T>(
        T[] expected,
        T[] actual,
        string message)
    {
        if (expected.Length != actual.Length)
            throw new Exception(
                $"{message} Expected length: {expected.Length}, Actual: {actual.Length}.");

        for (int i = 0; i < expected.Length; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(
                    expected[i],
                    actual[i]))
            {
                throw new Exception(
                    $"{message} Index: {i}, Expected: {expected[i]}, Actual: {actual[i]}.");
            }
        }
    }

    private static void Require(
        bool condition,
        string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
