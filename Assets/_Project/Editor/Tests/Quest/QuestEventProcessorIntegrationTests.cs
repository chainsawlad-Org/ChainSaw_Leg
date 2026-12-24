
using System;
using System.Collections.Generic;
using System.Text;
using ChainSawLeg.Coordination.Runtime;
using ChainSawLeg.Features.Quest;
using ChainSawLeg.Game.Shared;
using UnityEditor;
using UnityEngine;

public static class QuestEventProcessorIntegrationTests
{
    private const string QuestId = "test_quest";
    private const string QuestLineId = "test_quest_line";
    private const string StepId = "test_step";
    private const string EventType = "test.event";

    [MenuItem("ChainSawLeg/Tests/Quest/Run Quest Event Processor Tests")]
    public static void RunTests()
    {
        var report = new StringBuilder();

        int passed = 0;
        int failed = 0;

        RunTest("CurrentOnly ignores historical events",
            TestCurrentOnlyIgnoresHistoricalEvents,
            report, ref passed, ref failed);

        RunTest("IncludeHistory processes historical events",
            TestIncludeHistoryProcessesHistoricalEvents,
            report, ref passed, ref failed);

        RunTest("IncludeHistory does not double count",
            TestIncludeHistoryDoesNotDoubleCount,
            report, ref passed, ref failed);

        RunTest("TargetId filtering",
            TestTargetIdFiltering,
            report, ref passed, ref failed);

        RunTest("Multiple objectives share EventType",
            TestMultipleObjectivesShareEventType,
            report, ref passed, ref failed);

        RunTest("RequiredCount completion",
            TestRequiredCountCompletion,
            report, ref passed, ref failed);

        RunTest("Completed objective stops receiving events",
            TestCompletedObjectiveStopsReceivingEvents,
            report, ref passed, ref failed);

        RunTest("Any completion removes remaining step subscriptions",
            TestAnyCompletionRemovesRemainingSubscriptions,
            report, ref passed, ref failed);

        RunTest("Quest completion removes subscriptions",
            TestQuestCompletionRemovesSubscriptions,
            report, ref passed, ref failed);

        RunTest("Dispose removes subscriptions",
            TestDisposeRemovesSubscriptions,
            report, ref passed, ref failed);

        report.AppendLine();
        report.AppendLine($"Passed: {passed}");
        report.AppendLine($"Failed: {failed}");
        report.AppendLine($"Total: {passed + failed}");

        if (failed == 0)
        {
            Debug.Log(
                "[QuestEventProcessor Tests]\n" +
                report);
        }
        else
        {
            Debug.LogError(
                "[QuestEventProcessor Tests]\n" +
                report);
        }
    }

    private static void TestCurrentOnlyIgnoresHistoricalEvents()
    {
        using (TestFixture fixture = CreateFixture(
                   PastEventPolicy.CurrentOnly,
                   requiredCount: 2))
        {
            fixture.Publish("target_a");

            fixture.StartQuest();

            RequireEqual(
                0,
                fixture.GetObjectiveCount("objective_a"),
                "CurrentOnly processed an event published before activation.");

            fixture.Publish("target_a");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "CurrentOnly did not process a new event.");
        }
    }

    private static void TestIncludeHistoryProcessesHistoricalEvents()
    {
        using (TestFixture fixture = CreateFixture(
                   PastEventPolicy.IncludeHistory,
                   requiredCount: 2))
        {
            fixture.Publish("target_a");

            fixture.StartQuest();

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "IncludeHistory did not process the historical event.");
        }
    }

    private static void TestIncludeHistoryDoesNotDoubleCount()
    {
        using (TestFixture fixture = CreateFixture(
                   PastEventPolicy.IncludeHistory,
                   requiredCount: 3))
        {
            fixture.Publish("target_a");

            fixture.StartQuest();

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "Historical event was not processed exactly once.");

            fixture.Publish("target_a");

            RequireEqual(
                2,
                fixture.GetObjectiveCount("objective_a"),
                "New event was not processed exactly once.");
        }
    }

    private static void TestTargetIdFiltering()
    {
        using (TestFixture fixture = CreateFixture(
                   PastEventPolicy.CurrentOnly,
                   requiredCount: 3))
        {
            fixture.StartQuest();

            fixture.Publish("another_target");

            RequireEqual(
                0,
                fixture.GetObjectiveCount("objective_a"),
                "Event with a different TargetId changed progress.");

            fixture.Publish("target_a");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "Event with a matching TargetId was ignored.");
        }
    }

    private static void TestMultipleObjectivesShareEventType()
    {
        using (TestFixture fixture = CreateFixture(
                   new[]
                   {
                       CreateObjective(
                           "objective_a",
                           "target_a",
                           2),

                       CreateObjective(
                           "objective_b",
                           "target_b",
                           2)
                   }))
        {
            fixture.StartQuest();

            fixture.Publish("target_a");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "First objective did not receive its event.");

            RequireEqual(
                0,
                fixture.GetObjectiveCount("objective_b"),
                "Second objective received an event with another TargetId.");

            fixture.Publish("target_b");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "First objective received an unrelated event.");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_b"),
                "Second objective did not receive its event.");
        }
    }

    private static void TestRequiredCountCompletion()
    {
        using (TestFixture fixture = CreateFixture(
                   PastEventPolicy.CurrentOnly,
                   requiredCount: 2))
        {
            fixture.StartQuest();

            fixture.Publish("target_a");

            RequireEqual(
                QuestObjectiveStatus.Active,
                fixture.GetObjectiveStatus("objective_a"),
                "Objective completed before reaching RequiredCount.");

            fixture.Publish("target_a");

            RequireEqual(
                QuestObjectiveStatus.Completed,
                fixture.GetObjectiveStatus("objective_a"),
                "Objective did not complete at RequiredCount.");

            RequireEqual(
                2,
                fixture.GetObjectiveCount("objective_a"),
                "Objective progress count is incorrect.");
        }
    }

    private static void TestCompletedObjectiveStopsReceivingEvents()
    {
        using (TestFixture fixture = CreateFixture(
                   PastEventPolicy.CurrentOnly,
                   requiredCount: 1))
        {
            fixture.StartQuest();

            fixture.Publish("target_a");

            RequireEqual(
                QuestObjectiveStatus.Completed,
                fixture.GetObjectiveStatus("objective_a"),
                "Objective did not complete.");

            fixture.Publish("target_a");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "Completed objective received additional progress.");
        }
    }

    private static void TestAnyCompletionRemovesRemainingSubscriptions()
    {
        using (TestFixture fixture = CreateFixture(
                   new[]
                   {
                       CreateObjective(
                           "objective_a",
                           "target_a",
                           1),

                       CreateObjective(
                           "objective_b",
                           "target_b",
                           5)
                   },
                   ObjectiveCompletionPolicy.Any))
        {
            fixture.StartQuest();

            fixture.Publish("target_a");

            RequireEqual(
                QuestStepStatus.Completed,
                fixture.GetStepStatus(),
                "Step did not complete after the first objective.");

            int previousCount =
                fixture.GetObjectiveCount("objective_b");

            fixture.Publish("target_b");

            RequireEqual(
                previousCount,
                fixture.GetObjectiveCount("objective_b"),
                "Remaining objective subscription was not removed.");
        }
    }

    private static void TestQuestCompletionRemovesSubscriptions()
    {
        using (TestFixture fixture = CreateFixture(
                   PastEventPolicy.CurrentOnly,
                   requiredCount: 5))
        {
            fixture.StartQuest();

            fixture.Publish("target_a");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "Initial progress was not recorded.");

            bool completed = fixture.QuestService.CompleteQuest(QuestId);

            Require(
                completed,
                "Quest could not be completed.");

            RequireEqual(
                QuestStatus.Completed,
                fixture.QuestService.GetStatus(QuestId),
                "Quest status was not updated.");

            fixture.Publish("target_a");

            RequireEqual(
                1,
                fixture.GetObjectiveCount("objective_a"),
                "Completed quest continued receiving events.");
        }
    }

    private static void TestDisposeRemovesSubscriptions()
    {
        TestFixture fixture = CreateFixture(
            PastEventPolicy.CurrentOnly,
            requiredCount: 5);

        fixture.StartQuest();

        fixture.Publish("target_a");

        RequireEqual(
            1,
            fixture.GetObjectiveCount("objective_a"),
            "Initial progress was not recorded.");

        fixture.Processor.Dispose();

        fixture.Publish("target_a");

        RequireEqual(
            1,
            fixture.GetObjectiveCount("objective_a"),
            "Disposed processor continued receiving events.");

        fixture.Dispose();
    }

    private static QuestObjectiveDefinition CreateObjective(
        string id,
        string targetId,
        int requiredCount,
        PastEventPolicy pastEventPolicy = PastEventPolicy.CurrentOnly)
    {
        return new QuestObjectiveDefinition(
            id: id,
            descriptionKey: id + ".description",
            eventType: EventType,
            targetId: targetId,
            requiredCount: requiredCount,
            pastEventPolicy: pastEventPolicy);
    }

    private static TestFixture CreateFixture(
        PastEventPolicy pastEventPolicy,
        int requiredCount)
    {
        return CreateFixture(
            new[]
            {
                CreateObjective(
                    "objective_a",
                    "target_a",
                    requiredCount,
                    pastEventPolicy)
            });
    }

    private static TestFixture CreateFixture(
        QuestObjectiveDefinition[] objectives,
        ObjectiveCompletionPolicy completionPolicy =
            ObjectiveCompletionPolicy.All)
    {
        return new TestFixture(objectives, completionPolicy);
    }

    private static void RunTest(
        string name,
        Action test,
        StringBuilder report,
        ref int passed,
        ref int failed)
    {
        try
        {
            test();

            passed++;

            report.AppendLine($"[PASS] {name}");
        }
        catch (Exception exception)
        {
            failed++;

            report.AppendLine($"[FAIL] {name}");
            report.AppendLine(exception.ToString());
        }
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

    private static void RequireEqual<T>(
        T expected,
        T actual,
        string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new Exception(
                $"{message} Expected: {expected}. Actual: {actual}.");
        }
    }

    private sealed class TestFixture : IDisposable
    {
        private const string ObjectiveDescriptionKey =
            "test.objective.description";

        public MissionProgressionService QuestService { get; }

        public GameplayEventHistory History { get; }

        public GameplayEventBus EventBus { get; }

        public QuestEventProcessor Processor { get; }

        private readonly IGameplayEventPublisher publisher;

        public TestFixture(
            QuestObjectiveDefinition[] objectives,
            ObjectiveCompletionPolicy completionPolicy =
                ObjectiveCompletionPolicy.All)
        {
            QuestService = new MissionProgressionService();

            History = new GameplayEventHistory();

            EventBus = new GameplayEventBus(
                History,
                new TestDiagnostics());

            publisher = EventBus;

            QuestService.RegisterQuestLine(
                new QuestLineDefinition(
                    id: QuestLineId,
                    titleKey: "test.quest_line.title",
                    type: QuestLineType.Main,
                    rootQuestIds: new[] { QuestId }));

            QuestService.RegisterQuest(
                new QuestDefinition(
                    id: QuestId,
                    titleKey: "test.quest.title",
                    descriptionKey: "test.quest.description",
                    parentQuestId: null,
                    childQuestIds: Array.Empty<string>(),
                    prerequisiteQuestIds: Array.Empty<string>(),
                    activationPolicy: QuestActivationPolicy.Manual,
                    completionPolicy: QuestCompletionPolicy.Manual,
                    steps: new[]
                    {
                        new QuestStepDefinition(
                            id: StepId,
                            titleKey: "test.step.title",
                            descriptionKey: "test.step.description",
                            completionPolicy: completionPolicy,
                            objectives: objectives)
                    }));

            QuestService.Initialize();

            Processor = new QuestEventProcessor(
                QuestService,
                EventBus,
                History);
        }

        public void StartQuest()
        {
            Require(
                QuestService.StartQuest(QuestId),
                "Could not start test quest.");
        }

        public void Publish(string targetId)
        {
            publisher.Publish(
                EventType,
                "test_source",
                new TestTargetData(targetId));
        }

        public int GetObjectiveCount(string objectiveId)
        {
            QuestStepRuntimeState step = GetStep();

            foreach (QuestObjectiveRuntimeState objective in step.Objectives)
            {
                if (objective.ObjectiveId == objectiveId)
                    return objective.CurrentCount;
            }

            throw new InvalidOperationException(
                $"Objective '{objectiveId}' was not found.");
        }

        public QuestObjectiveStatus GetObjectiveStatus(string objectiveId)
        {
            QuestStepRuntimeState step = GetStep();

            foreach (QuestObjectiveRuntimeState objective in step.Objectives)
            {
                if (objective.ObjectiveId == objectiveId)
                    return objective.Status;
            }

            throw new InvalidOperationException(
                $"Objective '{objectiveId}' was not found.");
        }

        public QuestStepStatus GetStepStatus()
        {
            return GetStep().Status;
        }

        public void Dispose()
        {
            Processor.Dispose();
        }

        private QuestStepRuntimeState GetStep()
        {
            QuestRuntimeState questRuntime =
                QuestService.GetRuntimeState(QuestId);

            foreach (QuestStepRuntimeState step in questRuntime.Steps)
            {
                if (step.StepId == StepId)
                    return step;
            }

            throw new InvalidOperationException(
                $"Step '{StepId}' was not found.");
        }
    }

    private sealed class TestTargetData : IGameplayEventTargetData
    {
        public string TargetId { get; }

        public TestTargetData(string targetId)
        {
            TargetId = targetId;
        }
    }

    private sealed class TestDiagnostics : IGameplayEventDiagnostics
    {
        public void ReportHandlerException(
            IGameplayEvent gameplayEvent,
            Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}
