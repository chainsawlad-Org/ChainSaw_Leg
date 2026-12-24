
using System;
using System.Collections.Generic;
using System.Text;
using ChainSawLeg.Game.Shared;
using UnityEditor;
using UnityEngine;

public static class GameplayEventBusIntegrationTests
{
    private const string FirstEventType = "test.first";
    private const string SecondEventType = "test.second";
    private const string OuterEventType = "test.outer";
    private const string InnerEventType = "test.inner";

    private const string SourceId = "test_source";

    [MenuItem("ChainSawLeg/Gameplay Events/Tests/Test Event Bus")]
    public static void RunTests()
    {
        StringBuilder report = new StringBuilder();

        int passed = 0;
        int failed = 0;

        report.AppendLine("========================================");
        report.AppendLine("GAMEPLAY EVENT BUS INTEGRATION TEST");
        report.AppendLine("========================================");

        RunTest("Publish And History Recording",
            TestPublishAndHistoryRecording,
            report, ref passed, ref failed);

        RunTest("Subscriber Receives Event",
            TestSubscriberReceivesEvent,
            report, ref passed, ref failed);

        RunTest("EventType Filtering",
            TestEventTypeFiltering,
            report, ref passed, ref failed);

        RunTest("Multiple Subscribers",
            TestMultipleSubscribers,
            report, ref passed, ref failed);

        RunTest("Unsubscribe And Repeated Dispose",
            TestUnsubscribe,
            report, ref passed, ref failed);

        RunTest("EventType Data Type Consistency",
            TestEventTypeDataTypeConsistency,
            report, ref passed, ref failed);

        RunTest("Handler Exception Isolation",
            TestHandlerExceptionIsolation,
            report, ref passed, ref failed);

        RunTest("Diagnostics Exception Isolation",
            TestDiagnosticsExceptionIsolation,
            report, ref passed, ref failed);

        RunTest("Subscription Snapshot On Subscribe",
            TestSubscriptionSnapshotOnSubscribe,
            report, ref passed, ref failed);

        RunTest("Subscription Snapshot On Unsubscribe",
            TestSubscriptionSnapshotOnUnsubscribe,
            report, ref passed, ref failed);

        RunTest("Nested Synchronous Publication",
            TestNestedPublication,
            report, ref passed, ref failed);

        RunTest("Repeated Publications",
            TestRepeatedPublications,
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

    // --------------------------------------------------
    // Test 1. Publish And History Recording
    // --------------------------------------------------

    private static void TestPublishAndHistoryRecording()
    {
        GameplayEventHistory history = new GameplayEventHistory();
        TestDiagnostics diagnostics = new TestDiagnostics();

        GameplayEventBus bus = CreateBus(history, diagnostics);

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        bus.Publish(
            FirstEventType,
            SourceId,
            42);

        IReadOnlyList<GameplayEvent<int>> events =
            history.GetEventsAfter<int>(
                FirstEventType,
                cursor);

        Require(events.Count == 1,
            "Published event was not recorded in history.");

        GameplayEvent<int> gameplayEvent = events[0];

        Require(gameplayEvent.EventType == FirstEventType,
            "Incorrect EventType.");

        Require(gameplayEvent.SourceId == SourceId,
            "Incorrect SourceId.");

        Require(gameplayEvent.Data == 42,
            "Incorrect event data.");

        Require(!string.IsNullOrWhiteSpace(gameplayEvent.EventId),
            "EventId was not generated.");

        Require(gameplayEvent.Timestamp != default,
            "Timestamp was not generated.");

        Require(diagnostics.Exceptions.Count == 0,
            "Unexpected diagnostics exceptions.");
    }

    // --------------------------------------------------
    // Test 2. Subscriber Receives Event
    // --------------------------------------------------

    private static void TestSubscriberReceivesEvent()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        bool received = false;

        int receivedData = 0;

        string receivedSourceId = null;

        using (bus.Subscribe<int>(
            FirstEventType,
            gameplayEvent =>
            {
                received = true;
                receivedData = gameplayEvent.Data;
                receivedSourceId = gameplayEvent.SourceId;
            }))
        {
            bus.Publish(
                FirstEventType,
                SourceId,
                100);
        }

        Require(received,
            "Subscriber did not receive the event.");

        Require(receivedData == 100,
            "Subscriber received incorrect data.");

        Require(receivedSourceId == SourceId,
            "Subscriber received incorrect SourceId.");
    }

    // --------------------------------------------------
    // Test 3. EventType Filtering
    // --------------------------------------------------

    private static void TestEventTypeFiltering()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        List<int> firstEvents = new List<int>();
        List<int> secondEvents = new List<int>();

        using (bus.Subscribe<int>(
            FirstEventType,
            e => firstEvents.Add(e.Data)))
        using (bus.Subscribe<int>(
            SecondEventType,
            e => secondEvents.Add(e.Data)))
        {
            bus.Publish(FirstEventType, SourceId, 10);
            bus.Publish(SecondEventType, SourceId, 20);
            bus.Publish(FirstEventType, SourceId, 30);
            bus.Publish(SecondEventType, SourceId, 40);
        }

        RequireSequence(
            firstEvents,
            new[] { 10, 30 },
            "First event type received incorrect events.");

        RequireSequence(
            secondEvents,
            new[] { 20, 40 },
            "Second event type received incorrect events.");
    }

    // --------------------------------------------------
    // Test 4. Multiple Subscribers
    // --------------------------------------------------

    private static void TestMultipleSubscribers()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        List<int> receivedByFirst = new List<int>();
        List<int> receivedBySecond = new List<int>();
        List<int> receivedByThird = new List<int>();

        using (bus.Subscribe<int>(
            FirstEventType,
            e => receivedByFirst.Add(e.Data)))
        using (bus.Subscribe<int>(
            FirstEventType,
            e => receivedBySecond.Add(e.Data)))
        using (bus.Subscribe<int>(
            FirstEventType,
            e => receivedByThird.Add(e.Data)))
        {
            bus.Publish(FirstEventType, SourceId, 10);
            bus.Publish(FirstEventType, SourceId, 20);
        }

        RequireSequence(
            receivedByFirst,
            new[] { 10, 20 },
            "First subscriber received incorrect events.");

        RequireSequence(
            receivedBySecond,
            new[] { 10, 20 },
            "Second subscriber received incorrect events.");

        RequireSequence(
            receivedByThird,
            new[] { 10, 20 },
            "Third subscriber received incorrect events.");
    }

    // --------------------------------------------------
    // Test 5. Unsubscribe And Repeated Dispose
    // --------------------------------------------------

    private static void TestUnsubscribe()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        int receivedCount = 0;

        IDisposable subscription = bus.Subscribe<int>(
            FirstEventType,
            _ => receivedCount++);

        bus.Publish(FirstEventType, SourceId, 10);

        subscription.Dispose();
        subscription.Dispose();

        bus.Publish(FirstEventType, SourceId, 20);

        Require(receivedCount == 1,
            "Subscriber received an event after being disposed.");
    }

    // --------------------------------------------------
    // Test 6. EventType Data Type Consistency
    // --------------------------------------------------

    private static void TestEventTypeDataTypeConsistency()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        bus.Publish(
            FirstEventType,
            SourceId,
            10);

        AssertThrows<InvalidOperationException>(
            () => bus.Publish(
                FirstEventType,
                SourceId,
                "text"),
            "Publishing with incompatible data type did not throw.");

        AssertThrows<InvalidOperationException>(
            () => bus.Subscribe<string>(
                FirstEventType,
                _ => { }),
            "Subscribing with incompatible data type did not throw.");

        // Проверяем, что соответствие типа сохраняется,
        // даже если подписчиков ещё нет.
        GameplayEventHistory secondHistory =
            new GameplayEventHistory();

        GameplayEventBus secondBus = CreateBus(
            secondHistory,
            new TestDiagnostics());

        IDisposable subscription = secondBus.Subscribe<int>(
            SecondEventType,
            _ => { });

        subscription.Dispose();

        AssertThrows<InvalidOperationException>(
            () => secondBus.Publish(
                SecondEventType,
                SourceId,
                "text"),
            "EventType data type mapping was lost after unsubscribe.");
    }

    // --------------------------------------------------
    // Test 7. Handler Exception Isolation
    // --------------------------------------------------

    private static void TestHandlerExceptionIsolation()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        TestDiagnostics diagnostics = new TestDiagnostics();

        GameplayEventBus bus = CreateBus(
            history,
            diagnostics);

        bool secondHandlerCalled = false;

        using (bus.Subscribe<int>(
            FirstEventType,
            _ =>
            {
                throw new InvalidOperationException(
                    "Expected test exception.");
            }))
        using (bus.Subscribe<int>(
            FirstEventType,
            _ => secondHandlerCalled = true))
        {
            bus.Publish(
                FirstEventType,
                SourceId,
                10);
        }

        Require(secondHandlerCalled,
            "Exception in first handler stopped delivery to the second handler.");

        Require(diagnostics.Exceptions.Count == 1,
            "Handler exception was not reported exactly once.");

        Require(
            diagnostics.Exceptions[0] is InvalidOperationException,
            "Diagnostics received an incorrect exception type.");

        Require(diagnostics.Events[0].EventType == FirstEventType,
            "Diagnostics received an incorrect gameplay event.");
    }

    // --------------------------------------------------
    // Test 8. Diagnostics Exception Isolation
    // --------------------------------------------------

    private static void TestDiagnosticsExceptionIsolation()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        TestDiagnostics diagnostics = new TestDiagnostics
        {
            ThrowOnReport = true
        };

        GameplayEventBus bus = CreateBus(
            history,
            diagnostics);

        bool secondHandlerCalled = false;

        using (bus.Subscribe<int>(
            FirstEventType,
            _ =>
            {
                throw new InvalidOperationException(
                    "Expected handler exception.");
            }))
        using (bus.Subscribe<int>(
            FirstEventType,
            _ => secondHandlerCalled = true))
        {
            bus.Publish(
                FirstEventType,
                SourceId,
                10);
        }

        Require(secondHandlerCalled,
            "Exception in diagnostics stopped event delivery.");
    }

    // --------------------------------------------------
    // Test 9. Subscription Snapshot On Subscribe
    // --------------------------------------------------

    private static void TestSubscriptionSnapshotOnSubscribe()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        List<string> received = new List<string>();

        IDisposable lateSubscription = null;

        bool subscriptionCreated = false;

        using (bus.Subscribe<int>(
            FirstEventType,
            _ =>
            {
                received.Add("first");

                if (subscriptionCreated)
                    return;

                subscriptionCreated = true;

                lateSubscription = bus.Subscribe<int>(
                    FirstEventType,
                    __ => received.Add("late"));
            }))
        using (bus.Subscribe<int>(
            FirstEventType,
            _ => received.Add("second")))
        {
            bus.Publish(FirstEventType, SourceId, 10);

            RequireSequence(
                received,
                new[] { "first", "second" },
                "New subscriber received an event already being delivered.");

            received.Clear();

            bus.Publish(FirstEventType, SourceId, 20);

            RequireSequence(
                received,
                new[] { "first", "second", "late" },
                "New subscriber did not receive the next event.");
        }

        lateSubscription?.Dispose();
    }

    // --------------------------------------------------
    // Test 10. Subscription Snapshot On Unsubscribe
    // --------------------------------------------------

    private static void TestSubscriptionSnapshotOnUnsubscribe()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        List<string> received = new List<string>();

        IDisposable secondSubscription = null;

        using (bus.Subscribe<int>(
            FirstEventType,
            _ =>
            {
                received.Add("first");

                secondSubscription?.Dispose();
            }))
        {
            secondSubscription = bus.Subscribe<int>(
                FirstEventType,
                _ => received.Add("second"));

            bus.Publish(FirstEventType, SourceId, 10);

            RequireSequence(
                received,
                new[] { "first", "second" },
                "Unsubscribing during delivery changed the current snapshot.");

            received.Clear();

            bus.Publish(FirstEventType, SourceId, 20);

            RequireSequence(
                received,
                new[] { "first" },
                "Unsubscribed handler received the next event.");
        }

        secondSubscription.Dispose();
    }

    // --------------------------------------------------
    // Test 11. Nested Synchronous Publication
    // --------------------------------------------------

    private static void TestNestedPublication()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        List<string> executionOrder = new List<string>();

        using (bus.Subscribe<int>(
            InnerEventType,
            _ => executionOrder.Add("inner")))
        using (bus.Subscribe<int>(
            OuterEventType,
            _ =>
            {
                executionOrder.Add("outer_first");

                bus.Publish(
                    InnerEventType,
                    SourceId,
                    200);
            }))
        using (bus.Subscribe<int>(
            OuterEventType,
            _ => executionOrder.Add("outer_second")))
        {
            // Подписываемся на вложенное событие дополнительно,
            // чтобы проверить состояние истории в момент его доставки.
            using (bus.Subscribe<int>(
                InnerEventType,
                _ =>
                {
                    IReadOnlyList<GameplayEvent<int>> outerEvents =
                        history.GetEventsAfter<int>(
                            OuterEventType,
                            cursor);

                    Require(outerEvents.Count == 1,
                        "Outer event was not recorded before nested publication.");
                }))
            {
                bus.Publish(
                    OuterEventType,
                    SourceId,
                    100);
            }
        }

        RequireSequence(
            executionOrder,
            new[]
            {
                "outer_first",
                "inner",
                "outer_second"
            },
            "Nested publication was not delivered synchronously.");
    }

    // --------------------------------------------------
    // Test 12. Repeated Publications
    // --------------------------------------------------

    private static void TestRepeatedPublications()
    {
        GameplayEventHistory history = new GameplayEventHistory();

        GameplayEventBus bus = CreateBus(
            history,
            new TestDiagnostics());

        GameplayEventHistoryCursor cursor =
            history.CaptureCursor();

        bus.Publish(
            FirstEventType,
            SourceId,
            42);

        bus.Publish(
            FirstEventType,
            SourceId,
            42);

        IReadOnlyList<GameplayEvent<int>> events =
            history.GetEventsAfter<int>(
                FirstEventType,
                cursor);

        Require(events.Count == 2,
            "Repeated publications were not recorded separately.");

        Require(events[0].EventId != events[1].EventId,
            "Repeated publications received the same EventId.");

        Require(events[0].Data == events[1].Data,
            "Repeated publications have different data.");

        Require(events[0].SourceId == events[1].SourceId,
            "Repeated publications have different SourceId.");
    }

    // --------------------------------------------------
    // Helpers
    // --------------------------------------------------

    private static GameplayEventBus CreateBus(
        GameplayEventHistory history,
        IGameplayEventDiagnostics diagnostics)
    {
        return new GameplayEventBus(
            history,
            diagnostics);
    }

    private static void Require(
        bool condition,
        string message)
    {
        if (!condition)
        {
            throw new Exception(message);
        }
    }

    private static void RequireSequence<T>(
        IReadOnlyList<T> actual,
        IReadOnlyList<T> expected,
        string message)
    {
        if (actual.Count != expected.Count)
        {
            throw new Exception(
                $"{message} Expected count: {expected.Count}, actual: {actual.Count}.");
        }

        for (int i = 0; i < expected.Count; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(
                    actual[i],
                    expected[i]))
            {
                throw new Exception(
                    $"{message} Difference at index {i}. " +
                    $"Expected: {expected[i]}, actual: {actual[i]}.");
            }
        }
    }

    private static void AssertThrows<TException>(
        Action action,
        string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new Exception(message);
    }

    // --------------------------------------------------
    // Test Diagnostics
    // --------------------------------------------------

    private sealed class TestDiagnostics : IGameplayEventDiagnostics
    {
        public List<IGameplayEvent> Events { get; } =
            new List<IGameplayEvent>();

        public List<Exception> Exceptions { get; } =
            new List<Exception>();

        public bool ThrowOnReport { get; set; }

        public void ReportHandlerException(
            IGameplayEvent gameplayEvent,
            Exception exception)
        {
            Events.Add(gameplayEvent);
            Exceptions.Add(exception);

            if (ThrowOnReport)
            {
                throw new Exception(
                    "Expected diagnostics test exception.");
            }
        }
    }
}
