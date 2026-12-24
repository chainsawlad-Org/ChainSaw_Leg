
using System;
using System.Text;
using ChainSawLeg.Features.Quest;
using UnityEditor;
using UnityEngine;

public static class MissionProgressionServiceIntegrationTest
{
    [MenuItem("ChainSawLeg/Quest/Tests/Test Mission Progression")]
    public static void RunTests()
    {
        StringBuilder report = new StringBuilder();
        int passed = 0;
        int failed = 0;

        report.AppendLine("========================================");
        report.AppendLine("QUEST PROGRESSION INTEGRATION TEST");
        report.AppendLine("========================================");

        RunTest("Objective -> Step -> Quest -> Prerequisite",
            TestObjectiveStepQuestAndPrerequisite,
            report, ref passed, ref failed);

        RunTest("Parent -> Child -> Parent Completion",
            TestParentChildCompletion,
            report, ref passed, ref failed);

        RunTest("Fail Quest -> Children Cascade",
            TestFailQuestCascade,
            report, ref passed, ref failed);

        RunTest("Abandon Quest -> Children Cascade",
            TestAbandonQuestCascade,
            report, ref passed, ref failed);

        RunTest("Objective Policy Any -> Skip Remaining",
            TestObjectivePolicyAny,
            report, ref passed, ref failed);

        RunTest("Sequential Steps Activation",
            TestSequentialSteps,
            report, ref passed, ref failed);

        RunTest("Manual Quest Completion Policy",
            TestManualQuestCompletion,
            report, ref passed, ref failed);

        RunTest("All Steps And Children Completion",
            TestAllStepsAndChildrenCompletion,
            report, ref passed, ref failed);

        RunTest("Quest Activation Policies",
            TestQuestActivationPolicies,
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
            report.AppendLine(exception.Message);
        }
    }

    // =========================================================
    // TEST 1
    // Objective -> Step -> Quest -> Prerequisite
    // =========================================================

    private static void TestObjectiveStepQuestAndPrerequisite()
    {
        const string questId = "test_intro";
        const string stepId = "test_intro_step";
        const string objectiveId = "test_intro_objective";
        const string dependentQuestId = "test_followup";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestObjectiveDefinition objective =
            new QuestObjectiveDefinition(
                objectiveId,
                "test.intro.objective",
                "PlayerInteracted",
                "guard",
                2,
                PastEventPolicy.CurrentOnly);

        QuestStepDefinition step =
            new QuestStepDefinition(
                stepId,
                "test.intro.step.title",
                "test.intro.step.description",
                ObjectiveCompletionPolicy.All,
                new[] { objective });

        QuestDefinition quest =
            CreateQuest(
                questId,
                null,
                null,
                QuestCompletionPolicy.AllStepsCompleted,
                new[] { step });

        QuestDefinition dependentQuest =
            CreateQuest(
                dependentQuestId,
                null,
                new[] { questId },
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        service.RegisterQuest(quest);
        service.RegisterQuest(dependentQuest);
        service.Initialize();

        RequireStatus(service, questId, QuestStatus.Available,
            "Initial Quest should be Available.");

        RequireStatus(service, dependentQuestId, QuestStatus.Locked,
            "Dependent Quest should initially be Locked.");

        Require(service.StartQuest(questId),
            "Quest should start.");

        RequireStatus(service, questId, QuestStatus.InProgress,
            "Quest should become InProgress.");

        Require(!service.StartQuest(questId),
            "Quest should not start twice.");

        RequireStepStatus(service, questId, stepId,
            QuestStepStatus.Active,
            "First Step should become Active.");

        Require(service.AddObjectiveProgress(
                questId, stepId, objectiveId),
            "First objective progress should be accepted.");

        RequireStepStatus(service, questId, stepId,
            QuestStepStatus.Active,
            "Step should remain Active after first progress.");

        Require(service.AddObjectiveProgress(
                questId, stepId, objectiveId),
            "Second objective progress should be accepted.");

        RequireStepStatus(service, questId, stepId,
            QuestStepStatus.Completed,
            "Step should become Completed.");

        RequireStatus(service, questId, QuestStatus.Completed,
            "Quest should become Completed.");

        RequireStatus(service, dependentQuestId, QuestStatus.Available,
            "Dependent Quest should become Available.");

        Require(!service.AddObjectiveProgress(
                questId, stepId, objectiveId),
            "Progress should not be accepted for a completed Quest.");
    }

    // =========================================================
    // TEST 2
    // Parent -> Child -> Parent Completion
    // =========================================================

    private static void TestParentChildCompletion()
    {
        const string parentId = "test_parent";
        const string childId = "test_child";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestDefinition parent =
            CreateQuest(
                parentId,
                null,
                null,
                QuestCompletionPolicy.AllChildrenCompleted,
                Array.Empty<QuestStepDefinition>(),
                new[] { childId });

        QuestDefinition child =
            CreateQuest(
                childId,
                parentId,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        service.RegisterQuest(parent);
        service.RegisterQuest(child);
        service.Initialize();

        RequireStatus(service, parentId, QuestStatus.Available,
            "Parent should initially be Available.");

        RequireStatus(service, childId, QuestStatus.Locked,
            "Child should initially be Locked.");

        Require(service.StartQuest(parentId),
            "Parent should start.");

        RequireStatus(service, childId, QuestStatus.Available,
            "Child should become Available.");

        Require(service.StartQuest(childId),
            "Child should start.");

        Require(service.CompleteQuest(childId),
            "Child should complete.");

        RequireStatus(service, childId, QuestStatus.Completed,
            "Child should be Completed.");

        RequireStatus(service, parentId, QuestStatus.Completed,
            "Parent should automatically become Completed.");
    }

    // =========================================================
    // TEST 3
    // Fail Parent -> Children Cascade
    // =========================================================

    private static void TestFailQuestCascade()
    {
        const string parentId = "test_fail_parent";
        const string completedChildId = "test_fail_completed_child";
        const string availableChildId = "test_fail_available_child";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestDefinition parent =
            CreateQuest(
                parentId,
                null,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>(),
                new[] { completedChildId, availableChildId });

        QuestDefinition completedChild =
            CreateQuest(
                completedChildId,
                parentId,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        QuestDefinition availableChild =
            CreateQuest(
                availableChildId,
                parentId,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        service.RegisterQuest(parent);
        service.RegisterQuest(completedChild);
        service.RegisterQuest(availableChild);
        service.Initialize();

        Require(service.StartQuest(parentId),
            "Parent should start.");

        Require(service.StartQuest(completedChildId),
            "First Child should start.");

        Require(service.CompleteQuest(completedChildId),
            "First Child should complete.");

        RequireStatus(service, completedChildId, QuestStatus.Completed,
            "First Child should be Completed.");

        RequireStatus(service, availableChildId, QuestStatus.Available,
            "Second Child should remain Available.");

        Require(service.FailQuest(parentId),
            "Parent should fail.");

        RequireStatus(service, parentId, QuestStatus.Failed,
            "Parent should become Failed.");

        RequireStatus(service, completedChildId, QuestStatus.Completed,
            "Completed Child should remain Completed.");

        RequireStatus(service, availableChildId, QuestStatus.Failed,
            "Available Child should become Failed.");
    }

    // =========================================================
    // TEST 4
    // Abandon Parent -> Children Cascade
    // =========================================================

    private static void TestAbandonQuestCascade()
    {
        const string parentId = "test_abandon_parent";
        const string activeChildId = "test_abandon_active_child";
        const string availableChildId = "test_abandon_available_child";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestDefinition parent =
            CreateQuest(
                parentId,
                null,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>(),
                new[] { activeChildId, availableChildId });

        QuestDefinition activeChild =
            CreateQuest(
                activeChildId,
                parentId,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        QuestDefinition availableChild =
            CreateQuest(
                availableChildId,
                parentId,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        service.RegisterQuest(parent);
        service.RegisterQuest(activeChild);
        service.RegisterQuest(availableChild);
        service.Initialize();

        Require(service.StartQuest(parentId),
            "Parent should start.");

        Require(service.StartQuest(activeChildId),
            "First Child should start.");

        RequireStatus(service, activeChildId, QuestStatus.InProgress,
            "First Child should be InProgress.");

        RequireStatus(service, availableChildId, QuestStatus.Available,
            "Second Child should be Available.");

        Require(service.AbandonQuest(parentId),
            "Parent should be abandoned.");

        RequireStatus(service, parentId, QuestStatus.Abandoned,
            "Parent should become Abandoned.");

        RequireStatus(service, activeChildId, QuestStatus.Abandoned,
            "Active Child should become Abandoned.");

        RequireStatus(service, availableChildId, QuestStatus.Abandoned,
            "Available Child should become Abandoned.");

        TestAbandonAvailableQuest();
    }

    private static void TestAbandonAvailableQuest()
    {
        const string questId = "test_available_abandon";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestDefinition quest =
            CreateQuest(
                questId,
                null,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        service.RegisterQuest(quest);
        service.Initialize();

        RequireStatus(service, questId, QuestStatus.Available,
            "Quest should initially be Available.");

        Require(!service.FailQuest(questId),
            "Available Quest should not be failed.");

        Require(service.AbandonQuest(questId),
            "Available Quest should be abandonable.");

        RequireStatus(service, questId, QuestStatus.Abandoned,
            "Available Quest should become Abandoned.");
    }

    // =========================================================
    // TEST 5
    // ObjectiveCompletionPolicy.Any
    // =========================================================

    private static void TestObjectivePolicyAny()
    {
        const string questId = "test_any_quest";
        const string stepId = "test_any_step";
        const string firstObjectiveId = "test_any_first";
        const string secondObjectiveId = "test_any_second";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestObjectiveDefinition firstObjective =
            new QuestObjectiveDefinition(
                firstObjectiveId,
                "test.any.first",
                "PlayerInteracted",
                "object_a",
                1,
                PastEventPolicy.CurrentOnly);

        QuestObjectiveDefinition secondObjective =
            new QuestObjectiveDefinition(
                secondObjectiveId,
                "test.any.second",
                "PlayerInteracted",
                "object_b",
                1,
                PastEventPolicy.CurrentOnly);

        QuestStepDefinition step =
            new QuestStepDefinition(
                stepId,
                "test.any.step.title",
                "test.any.step.description",
                ObjectiveCompletionPolicy.Any,
                new[] { firstObjective, secondObjective });

        QuestDefinition quest =
            CreateQuest(
                questId,
                null,
                null,
                QuestCompletionPolicy.AllStepsCompleted,
                new[] { step });

        service.RegisterQuest(quest);
        service.Initialize();

        Require(service.StartQuest(questId),
            "Quest should start.");

        Require(service.AddObjectiveProgress(
                questId, stepId, firstObjectiveId),
            "First Objective progress should be accepted.");

        RequireStepStatus(service, questId, stepId,
            QuestStepStatus.Completed,
            "Step should complete after first Objective.");

        QuestStepRuntimeState runtimeStep =
            GetStep(service.GetRuntimeState(questId), stepId);

        RequireObjectiveStatus(
            runtimeStep,
            firstObjectiveId,
            QuestObjectiveStatus.Completed,
            "Completed Objective should remain Completed.");

        RequireObjectiveStatus(
            runtimeStep,
            secondObjectiveId,
            QuestObjectiveStatus.Skipped,
            "Remaining Objective should become Skipped.");

        RequireStatus(service, questId, QuestStatus.Completed,
            "Quest should complete after its only Step.");

        Require(!service.AddObjectiveProgress(
                questId, stepId, secondObjectiveId),
            "Skipped Objective should not accept progress.");
    }

    // =========================================================
    // TEST 6
    // Sequential Steps Activation
    // =========================================================

    private static void TestSequentialSteps()
    {
        const string questId = "test_sequential_quest";
        const string firstStepId = "test_sequential_step_1";
        const string secondStepId = "test_sequential_step_2";

        const string firstObjectiveId = "test_sequential_objective_1";
        const string secondObjectiveId = "test_sequential_objective_2";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestObjectiveDefinition firstObjective =
            CreateObjective(firstObjectiveId, "object_a");

        QuestObjectiveDefinition secondObjective =
            CreateObjective(secondObjectiveId, "object_b");

        QuestStepDefinition firstStep =
            new QuestStepDefinition(
                firstStepId,
                "test.sequential.step1.title",
                "test.sequential.step1.description",
                ObjectiveCompletionPolicy.All,
                new[] { firstObjective });

        QuestStepDefinition secondStep =
            new QuestStepDefinition(
                secondStepId,
                "test.sequential.step2.title",
                "test.sequential.step2.description",
                ObjectiveCompletionPolicy.All,
                new[] { secondObjective });

        QuestDefinition quest =
            CreateQuest(
                questId,
                null,
                null,
                QuestCompletionPolicy.AllStepsCompleted,
                new[] { firstStep, secondStep });

        service.RegisterQuest(quest);
        service.Initialize();

        Require(service.StartQuest(questId),
            "Quest should start.");

        QuestRuntimeState runtimeState =
            service.GetRuntimeState(questId);

        Require(
            runtimeState.CurrentStepId == firstStepId,
            "First Step should be the current Step.");

        RequireStepStatus(service, questId, firstStepId,
            QuestStepStatus.Active,
            "First Step should be Active.");

        RequireStepStatus(service, questId, secondStepId,
            QuestStepStatus.Locked,
            "Second Step should initially be Locked.");

        Require(service.AddObjectiveProgress(
                questId, firstStepId, firstObjectiveId),
            "First Step objective should complete.");

        RequireStepStatus(service, questId, firstStepId,
            QuestStepStatus.Completed,
            "First Step should remain Completed.");

        RequireStepStatus(service, questId, secondStepId,
            QuestStepStatus.Active,
            "Second Step should become Active.");

        Require(
            runtimeState.CurrentStepId == secondStepId,
            "Second Step should become the current Step.");

        Require(service.AddObjectiveProgress(
                questId, secondStepId, secondObjectiveId),
            "Second Step objective should complete.");

        RequireStepStatus(service, questId, secondStepId,
            QuestStepStatus.Completed,
            "Second Step should become Completed.");

        Require(
            runtimeState.CurrentStepId == null,
            "CurrentStepId should be null after the final Step.");

        RequireStatus(service, questId, QuestStatus.Completed,
            "Quest should complete after all Steps.");
    }

    // =========================================================
    // TEST 7
    // QuestCompletionPolicy.Manual
    // =========================================================

    private static void TestManualQuestCompletion()
    {
        const string questId = "test_manual_completion_quest";
        const string stepId = "test_manual_completion_step";
        const string objectiveId = "test_manual_completion_objective";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestObjectiveDefinition objective =
            CreateObjective(objectiveId, "test_object");

        QuestStepDefinition step =
            new QuestStepDefinition(
                stepId,
                "test.manual.step.title",
                "test.manual.step.description",
                ObjectiveCompletionPolicy.All,
                new[] { objective });

        QuestDefinition quest =
            CreateQuest(
                questId,
                null,
                null,
                QuestCompletionPolicy.Manual,
                new[] { step });

        service.RegisterQuest(quest);
        service.Initialize();

        Require(service.StartQuest(questId),
            "Quest should start.");

        Require(service.AddObjectiveProgress(
                questId, stepId, objectiveId),
            "Objective should complete.");

        RequireStepStatus(service, questId, stepId,
            QuestStepStatus.Completed,
            "Step should become Completed.");

        RequireStatus(service, questId, QuestStatus.InProgress,
            "Quest should remain InProgress with Manual policy.");

        Require(service.CompleteQuest(questId),
            "Explicit CompleteQuest should succeed.");

        RequireStatus(service, questId, QuestStatus.Completed,
            "Quest should become Completed after explicit completion.");

        Require(!service.CompleteQuest(questId),
            "Completed Quest should not be completed again.");
    }

    // =========================================================
    // TEST 8
    // AllStepsAndChildrenCompleted
    // =========================================================

    private static void TestAllStepsAndChildrenCompletion()
    {
        const string parentId = "test_all_steps_children_parent";
        const string childId = "test_all_steps_children_child";
        const string stepId = "test_all_steps_children_step";
        const string objectiveId = "test_all_steps_children_objective";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestObjectiveDefinition objective =
            CreateObjective(objectiveId, "test_object");

        QuestStepDefinition step =
            new QuestStepDefinition(
                stepId,
                "test.all_steps_children.step.title",
                "test.all_steps_children.step.description",
                ObjectiveCompletionPolicy.All,
                new[] { objective });

        QuestDefinition parent =
            CreateQuest(
                parentId,
                null,
                null,
                QuestCompletionPolicy.AllStepsAndChildrenCompleted,
                new[] { step },
                new[] { childId });

        QuestDefinition child =
            CreateQuest(
                childId,
                parentId,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        service.RegisterQuest(parent);
        service.RegisterQuest(child);
        service.Initialize();

        Require(service.StartQuest(parentId),
            "Parent should start.");

        RequireStatus(service, childId, QuestStatus.Available,
            "Child should become Available after Parent starts.");

        Require(service.AddObjectiveProgress(
                parentId, stepId, objectiveId),
            "Parent Step objective should complete.");

        RequireStepStatus(service, parentId, stepId,
            QuestStepStatus.Completed,
            "Parent Step should become Completed.");

        RequireStatus(service, parentId, QuestStatus.InProgress,
            "Parent should remain InProgress while Child is unfinished.");

        Require(service.StartQuest(childId),
            "Child should start.");

        Require(service.CompleteQuest(childId),
            "Child should complete.");

        RequireStatus(service, childId, QuestStatus.Completed,
            "Child should become Completed.");

        RequireStatus(service, parentId, QuestStatus.Completed,
            "Parent should complete after both Steps and Children are completed.");
    }

    // =========================================================
    // TEST 9
    // QuestActivationPolicy
    // =========================================================

    private static void TestQuestActivationPolicies()
    {
        const string prerequisiteId = "test_activation_prerequisite";
        const string manualQuestId = "test_activation_manual";
        const string automaticQuestId = "test_activation_automatic";
        const string manualOrAutomaticQuestId = "test_activation_manual_or_automatic";

        MissionProgressionService service =
            new MissionProgressionService();

        QuestDefinition prerequisite =
            CreateQuest(
                prerequisiteId,
                null,
                null,
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>());

        QuestDefinition manualQuest =
            CreateQuest(
                manualQuestId,
                null,
                new[] { prerequisiteId },
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>(),
                activationPolicy: QuestActivationPolicy.Manual);

        QuestDefinition automaticQuest =
            CreateQuest(
                automaticQuestId,
                null,
                new[] { prerequisiteId },
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>(),
                activationPolicy: QuestActivationPolicy.Automatic);

        QuestDefinition manualOrAutomaticQuest =
            CreateQuest(
                manualOrAutomaticQuestId,
                null,
                new[] { prerequisiteId },
                QuestCompletionPolicy.Manual,
                Array.Empty<QuestStepDefinition>(),
                activationPolicy: QuestActivationPolicy.ManualOrAutomatic);

        service.RegisterQuest(prerequisite);
        service.RegisterQuest(manualQuest);
        service.RegisterQuest(automaticQuest);
        service.RegisterQuest(manualOrAutomaticQuest);
        service.Initialize();

        RequireStatus(service, prerequisiteId, QuestStatus.Available,
            "Prerequisite should initially be Available.");

        RequireStatus(service, manualQuestId, QuestStatus.Locked,
            "Manual Quest should initially be Locked.");

        RequireStatus(service, automaticQuestId, QuestStatus.Locked,
            "Automatic Quest should initially be Locked.");

        RequireStatus(service, manualOrAutomaticQuestId, QuestStatus.Locked,
            "ManualOrAutomatic Quest should initially be Locked.");

        Require(service.StartQuest(prerequisiteId),
            "Prerequisite should start.");

        Require(service.CompleteQuest(prerequisiteId),
            "Prerequisite should complete.");

        RequireStatus(service, manualQuestId, QuestStatus.Available,
            "Manual Quest should become Available.");

        RequireStatus(service, automaticQuestId, QuestStatus.InProgress,
            "Automatic Quest should start when it becomes Available.");

        RequireStatus(service, manualOrAutomaticQuestId, QuestStatus.InProgress,
            "ManualOrAutomatic Quest should start automatically when it becomes Available.");

        Require(service.StartQuest(manualQuestId),
            "Manual Quest should be startable explicitly.");

        RequireStatus(service, manualQuestId, QuestStatus.InProgress,
            "Manual Quest should become InProgress after explicit start.");

        Require(!service.StartQuest(automaticQuestId),
            "Already started Automatic Quest should not start twice.");

        Require(!service.StartQuest(manualOrAutomaticQuestId),
            "Already started ManualOrAutomatic Quest should not start twice.");
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static QuestDefinition CreateQuest(
        string id,
        string parentQuestId,
        string[] prerequisiteQuestIds,
        QuestCompletionPolicy completionPolicy,
        QuestStepDefinition[] steps,
        string[] childQuestIds = null,
        QuestActivationPolicy activationPolicy = QuestActivationPolicy.Manual)
    {
        return new QuestDefinition(
            id,
            $"test.{id}.title",
            $"test.{id}.description",
            parentQuestId,
            childQuestIds ?? Array.Empty<string>(),
            prerequisiteQuestIds ?? Array.Empty<string>(),
            activationPolicy,
            completionPolicy,
            steps);
    }

    private static QuestObjectiveDefinition CreateObjective(
        string id,
        string targetId)
    {
        return new QuestObjectiveDefinition(
            id,
            $"test.{id}.description",
            "PlayerInteracted",
            targetId,
            1,
            PastEventPolicy.CurrentOnly);
    }

    private static QuestStepRuntimeState GetStep(
        QuestRuntimeState runtimeState,
        string stepId)
    {
        foreach (QuestStepRuntimeState step in runtimeState.Steps)
        {
            if (step.StepId == stepId)
                return step;
        }

        throw new Exception(
            $"Step '{stepId}' not found in quest '{runtimeState.QuestId}'.");
    }

    private static void RequireStepStatus(
        MissionProgressionService service,
        string questId,
        string stepId,
        QuestStepStatus expectedStatus,
        string message)
    {
        QuestStepStatus actualStatus =
            GetStep(service.GetRuntimeState(questId), stepId).Status;

        Require(
            actualStatus == expectedStatus,
            $"{message} Expected: {expectedStatus}, Actual: {actualStatus}.");
    }

    private static void RequireObjectiveStatus(
        QuestStepRuntimeState step,
        string objectiveId,
        QuestObjectiveStatus expectedStatus,
        string message)
    {
        foreach (QuestObjectiveRuntimeState objective in step.Objectives)
        {
            if (objective.ObjectiveId != objectiveId)
                continue;

            Require(
                objective.Status == expectedStatus,
                $"{message} Expected: {expectedStatus}, Actual: {objective.Status}.");

            return;
        }

        throw new Exception(
            $"Objective '{objectiveId}' not found in Step '{step.StepId}'.");
    }

    private static void RequireStatus(
        MissionProgressionService service,
        string questId,
        QuestStatus expectedStatus,
        string message)
    {
        QuestStatus actualStatus = service.GetStatus(questId);

        Require(
            actualStatus == expectedStatus,
            $"{message} Expected: {expectedStatus}, Actual: {actualStatus}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
