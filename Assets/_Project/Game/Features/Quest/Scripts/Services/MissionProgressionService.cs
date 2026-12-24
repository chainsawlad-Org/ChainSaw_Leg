
using System;
using System.Collections.Generic;
using System.Linq;

namespace ChainSawLeg.Features.Quest
{
    public sealed class MissionProgressionService
    {
        private readonly Dictionary<string, QuestLineDefinition> questLines =
            new Dictionary<string, QuestLineDefinition>();

        private readonly Dictionary<string, QuestDefinition> quests =
            new Dictionary<string, QuestDefinition>();

        private readonly Dictionary<string, QuestStatus> statuses =
            new Dictionary<string, QuestStatus>();

        private readonly Dictionary<string, QuestRuntimeState> runtimeStates =
            new Dictionary<string, QuestRuntimeState>();

        private bool isInitialized;
        private bool isRefreshingAvailability;

        public event Action<string, QuestStatus, QuestStatus> QuestStatusChanged;

        public event Action<string, string> QuestStepCompleted;

        public event Action<string, string, string, int>
            ObjectiveProgressChanged;

        public event Action<string, string, string>
            QuestObjectiveCompleted;

        public event Action<QuestObjectiveActivation> ObjectiveActivated;

        public bool IsInitialized => isInitialized;

        // Registration

        public void RegisterQuestLine(QuestLineDefinition definition)
        {
            EnsureNotInitialized();

            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            if (string.IsNullOrWhiteSpace(definition.Id))
                throw new InvalidOperationException(
                    "Quest line has an empty ID.");

            if (questLines.ContainsKey(definition.Id))
                throw new InvalidOperationException(
                    $"Quest line '{definition.Id}' is already registered.");

            questLines.Add(definition.Id, definition);
        }

        public void RegisterQuest(QuestDefinition definition)
        {
            EnsureNotInitialized();

            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            if (string.IsNullOrWhiteSpace(definition.Id))
                throw new InvalidOperationException(
                    "Quest has an empty ID.");

            if (quests.ContainsKey(definition.Id))
                throw new InvalidOperationException(
                    $"Quest '{definition.Id}' is already registered.");

            quests.Add(definition.Id, definition);
            statuses.Add(definition.Id, QuestStatus.Locked);
        }

        // Initialization

        public void Initialize()
        {
            if (isInitialized)
                return;

            ValidateDefinitions();

            foreach (QuestDefinition definition in quests.Values)
            {
                runtimeStates.Add(
                    definition.Id,
                    new QuestRuntimeState(definition));
            }

            isInitialized = true;

            RefreshAvailability();
        }

        // Quest activation

        /// <summary>
        /// Attempts to start a quest manually.
        /// Automatic quests cannot be started through this method.
        /// </summary>
        public bool StartQuest(string questId)
        {
            EnsureInitialized();

            if (!quests.TryGetValue(
                    questId,
                    out QuestDefinition definition))
                return false;

            if (definition.ActivationPolicy ==
                QuestActivationPolicy.Automatic)
                return false;

            return StartQuestInternal(questId);
        }

        /// <summary>
        /// Starts a quest automatically.
        /// This method is intended for internal progression.
        /// </summary>
        private bool StartQuestAutomatically(string questId)
        {
            if (!quests.TryGetValue(
                    questId,
                    out QuestDefinition definition))
                return false;

            if (definition.ActivationPolicy ==
                QuestActivationPolicy.Manual)
                return false;

            return StartQuestInternal(questId);
        }

        /// <summary>
        /// Starts a quest as an explicit game-start override.
        /// Intended for QuestStartupInitializer.
        /// </summary>
        public bool StartQuestOnGameStart(string questId)
        {
            EnsureInitialized();

            return StartQuestInternal(questId);
        }

        private bool StartQuestInternal(string questId)
        {
            if (!statuses.TryGetValue(
                    questId,
                    out QuestStatus status))
                return false;

            if (status != QuestStatus.Available)
                return false;

            SetStatus(questId, QuestStatus.InProgress);

            QuestRuntimeState runtime = runtimeStates[questId];

            if (runtime.ActivateFirstStep())
            {
                NotifyStepObjectivesActivated(
                    questId,
                    runtime.CurrentStepId);
            }


            TryCompleteQuestByPolicy(questId);

            RefreshAvailability();

            return true;
        }

        // Quest completion

        public bool CompleteQuest(string questId)
        {
            EnsureInitialized();

            if (!statuses.TryGetValue(
                    questId,
                    out QuestStatus status))
                return false;

            if (status != QuestStatus.InProgress)
                return false;

            SetStatus(questId, QuestStatus.Completed);

            runtimeStates[questId].SkipRemainingSteps();

            CompleteEligibleParents(questId);

            RefreshAvailability();

            return true;
        }

        public bool FailQuest(string questId)
        {
            EnsureInitialized();

            if (!statuses.TryGetValue(
                    questId,
                    out QuestStatus status))
                return false;

            if (status != QuestStatus.InProgress)
                return false;

            SetStatus(questId, QuestStatus.Failed);

            runtimeStates[questId].SkipRemainingSteps();

            SetDescendantsStatus(
                questId,
                QuestStatus.Failed);

            RefreshAvailability();

            return true;
        }

        public bool AbandonQuest(string questId)
        {
            EnsureInitialized();

            if (!statuses.TryGetValue(
                    questId,
                    out QuestStatus status))
                return false;

            if (status != QuestStatus.InProgress &&
                status != QuestStatus.Available)
                return false;

            SetStatus(questId, QuestStatus.Abandoned);

            runtimeStates[questId].SkipRemainingSteps();

            SetDescendantsStatus(
                questId,
                QuestStatus.Abandoned);

            RefreshAvailability();

            return true;
        }

        // Objective progression

        public bool AddObjectiveProgress(
            string questId,
            string stepId,
            string objectiveId,
            int amount = 1)
        {
            EnsureInitialized();

            if (amount <= 0)
                return false;

            if (!statuses.TryGetValue(
                    questId,
                    out QuestStatus questStatus) ||
                questStatus != QuestStatus.InProgress)
                return false;

            QuestDefinition definition = quests[questId];
            QuestRuntimeState runtime = runtimeStates[questId];

            QuestStepDefinition stepDefinition =
                definition.Steps.FirstOrDefault(
                    step => step.Id == stepId);

            if (stepDefinition == null)
                return false;

            QuestStepRuntimeState stepRuntime =
                runtime.FindStep(stepId);

            if (stepRuntime == null ||
                stepRuntime.Status != QuestStepStatus.Active)
                return false;

            QuestObjectiveDefinition objectiveDefinition =
                stepDefinition.Objectives.FirstOrDefault(
                    objective => objective.Id == objectiveId);

            if (objectiveDefinition == null)
                return false;

            QuestObjectiveRuntimeState objectiveRuntime =
                stepRuntime.FindObjective(objectiveId);

            if (objectiveRuntime == null ||
                objectiveRuntime.Status != QuestObjectiveStatus.Active)
                return false;

            if (!objectiveRuntime.AddProgress(
                    amount,
                    objectiveDefinition.RequiredCount))
                return false;

            ObjectiveProgressChanged?.Invoke(
                questId,
                stepId,
                objectiveId,
                objectiveRuntime.CurrentCount);

            if (objectiveRuntime.Status ==
                QuestObjectiveStatus.Completed)
            {
                QuestObjectiveCompleted?.Invoke(
                    questId,
                    stepId,
                    objectiveId);
            }

            TryCompleteStep(
                questId,
                stepDefinition,
                stepRuntime,
                runtime);

            return true;
        }

        private void TryCompleteStep(
            string questId,
            QuestStepDefinition definition,
            QuestStepRuntimeState runtimeStep,
            QuestRuntimeState runtimeQuest)
        {
            if (runtimeStep.Status != QuestStepStatus.Active)
                return;

            bool completed;

            switch (definition.CompletionPolicy)
            {
                case ObjectiveCompletionPolicy.All:
                    completed = runtimeStep.Objectives.All(
                        objective =>
                            objective.Status ==
                            QuestObjectiveStatus.Completed);
                    break;

                case ObjectiveCompletionPolicy.Any:
                    completed = runtimeStep.Objectives.Any(
                        objective =>
                            objective.Status ==
                            QuestObjectiveStatus.Completed);
                    break;

                default:
                    return;
            }

            if (!completed)
                return;

            if (definition.CompletionPolicy ==
                ObjectiveCompletionPolicy.Any)
            {
                runtimeStep.SkipRemainingObjectives();
            }

            if (!runtimeStep.Complete())
                return;

            QuestStepCompleted?.Invoke(
                questId,
                definition.Id);

            if (runtimeQuest.ActivateNextStep(definition.Id))
            {
                NotifyStepObjectivesActivated(
                    questId,
                    runtimeQuest.CurrentStepId);
            }


            TryCompleteQuestByPolicy(questId);
        }

        // Automatic completion

        private void TryCompleteQuestByPolicy(string questId)
        {
            if (!statuses.TryGetValue(
                    questId,
                    out QuestStatus status) ||
                status != QuestStatus.InProgress)
                return;

            QuestDefinition definition = quests[questId];
            QuestRuntimeState runtime = runtimeStates[questId];

            bool stepsCompleted = runtime.AreAllStepsCompleted();

            bool childrenCompleted =
                definition.ChildQuestIds.Count > 0 &&
                definition.ChildQuestIds.All(
                    childId =>
                        statuses[childId] == QuestStatus.Completed);

            bool shouldComplete;

            switch (definition.CompletionPolicy)
            {
                case QuestCompletionPolicy.Manual:
                    return;

                case QuestCompletionPolicy.AllStepsCompleted:
                    shouldComplete = stepsCompleted;
                    break;

                case QuestCompletionPolicy.AllChildrenCompleted:
                    shouldComplete = childrenCompleted;
                    break;

                case QuestCompletionPolicy.AllStepsAndChildrenCompleted:
                    shouldComplete =
                        stepsCompleted && childrenCompleted;
                    break;

                default:
                    return;
            }

            if (shouldComplete)
                CompleteQuest(questId);
        }

        // Parent progression

        private void CompleteEligibleParents(string questId)
        {
            if (!quests.TryGetValue(
                    questId,
                    out QuestDefinition child))
                return;

            string parentId = child.ParentQuestId;

            while (!string.IsNullOrWhiteSpace(parentId))
            {
                if (!quests.TryGetValue(
                        parentId,
                        out QuestDefinition parent))
                    return;

                if (statuses[parentId] != QuestStatus.InProgress)
                    return;

                TryCompleteQuestByPolicy(parentId);

                if (statuses[parentId] != QuestStatus.Completed)
                    return;

                child = parent;
                parentId = parent.ParentQuestId;
            }
        }

        // Descendant progression

        private void SetDescendantsStatus(
            string questId,
            QuestStatus targetStatus)
        {
            QuestDefinition definition = quests[questId];

            foreach (string childId in definition.ChildQuestIds)
            {
                QuestStatus childStatus = statuses[childId];

                // Completed quests must remain completed.
                // Other terminal statuses are preserved, but their
                // descendants must still be visited.
                if (childStatus != QuestStatus.Completed &&
                    childStatus != QuestStatus.Failed &&
                    childStatus != QuestStatus.Abandoned)
                {
                    SetStatus(childId, targetStatus);

                    runtimeStates[childId].SkipRemainingSteps();
                }

                SetDescendantsStatus(
                    childId,
                    targetStatus);
            }
        }

        // Availability

        private void RefreshAvailability()
        {
            if (isRefreshingAvailability)
                return;

            isRefreshingAvailability = true;

            try
            {
                bool changed;

                do
                {
                    changed = false;

                    // First, make all eligible quests available.
                    foreach (QuestDefinition definition in quests.Values)
                    {
                        string questId = definition.Id;

                        if (statuses[questId] != QuestStatus.Locked)
                            continue;

                        if (!CanBecomeAvailable(definition))
                            continue;

                        SetStatus(
                            questId,
                            QuestStatus.Available);

                        changed = true;
                    }

                    // Then, start automatic quests.
                    // StartQuestInternal does not recursively refresh.
                    List<string> automaticQuestIds =
                        quests.Values
                            .Where(definition =>
                                definition.ActivationPolicy !=
                                    QuestActivationPolicy.Manual &&
                                statuses[definition.Id] ==
                                    QuestStatus.Available)
                            .Select(definition => definition.Id)
                            .ToList();

                    foreach (string automaticQuestId in automaticQuestIds)
                    {
                        if (StartQuestAutomatically(automaticQuestId))
                            changed = true;
                    }
                }
                while (changed);
            }
            finally
            {
                isRefreshingAvailability = false;
            }
        }

        private bool CanBecomeAvailable(QuestDefinition definition)
        {
            if (!string.IsNullOrWhiteSpace(definition.ParentQuestId))
            {
                if (!statuses.TryGetValue(
                        definition.ParentQuestId,
                        out QuestStatus parentStatus) ||
                    parentStatus != QuestStatus.InProgress)
                    return false;
            }

            foreach (string prerequisiteId in definition.PrerequisiteQuestIds)
            {
                if (!statuses.TryGetValue(
                        prerequisiteId,
                        out QuestStatus prerequisiteStatus) ||
                    prerequisiteStatus != QuestStatus.Completed)
                    return false;
            }

            return true;
        }

        // Status changes

        private void SetStatus(
            string questId,
            QuestStatus newStatus)
        {
            QuestStatus oldStatus = statuses[questId];

            if (oldStatus == newStatus)
                return;

            statuses[questId] = newStatus;

            QuestStatusChanged?.Invoke(
                questId,
                oldStatus,
                newStatus);
        }

        // Queries

        public QuestStatus GetStatus(string questId)
        {
            EnsureInitialized();

            if (!statuses.TryGetValue(
                    questId,
                    out QuestStatus status))
            {
                throw new KeyNotFoundException(
                    $"Quest '{questId}' is not registered.");
            }

            return status;
        }

        public bool TryGetStatus(
            string questId,
            out QuestStatus status)
        {
            EnsureInitialized();

            return statuses.TryGetValue(
                questId,
                out status);
        }

        public QuestRuntimeState GetRuntimeState(string questId)
        {
            EnsureInitialized();

            if (!runtimeStates.TryGetValue(
                    questId,
                    out QuestRuntimeState state))
            {
                throw new KeyNotFoundException(
                    $"Quest '{questId}' is not registered.");
            }

            return state;
        }

        public bool TryGetRuntimeState(
            string questId,
            out QuestRuntimeState state)
        {
            EnsureInitialized();

            return runtimeStates.TryGetValue(
                questId,
                out state);
        }

        public bool TryGetQuestDefinition(
            string questId,
            out QuestDefinition definition)
        {
            return quests.TryGetValue(
                questId,
                out definition);
        }

        public bool TryGetQuestLineDefinition(
            string questLineId,
            out QuestLineDefinition definition)
        {
            return questLines.TryGetValue(
                questLineId,
                out definition);
        }

        // Validation

        private void ValidateDefinitions()
        {
            foreach (QuestDefinition quest in quests.Values)
            {
                ValidateQuestIdentity(quest);
                ValidateQuestHierarchy(quest);
                ValidateQuestSteps(quest);
                ValidateCompletionPolicy(quest);
                ValidateQuestEnums(quest);
            }

            foreach (QuestLineDefinition line in questLines.Values)
            {
                ValidateQuestLine(line);
            }

            ValidateNoHierarchyCycles();
            ValidateNoPrerequisiteCycles();
        }

        private void ValidateQuestIdentity(QuestDefinition quest)
        {
            if (quest == null)
                throw new InvalidOperationException(
                    "Quest collection contains a null definition.");

            if (string.IsNullOrWhiteSpace(quest.Id))
                throw new InvalidOperationException(
                    "Quest has an empty ID.");

            if (quest.ChildQuestIds == null)
                throw new InvalidOperationException(
                    $"Quest '{quest.Id}' has a null ChildQuestIds collection.");

            if (quest.PrerequisiteQuestIds == null)
                throw new InvalidOperationException(
                    $"Quest '{quest.Id}' has a null PrerequisiteQuestIds collection.");

            if (quest.Steps == null)
                throw new InvalidOperationException(
                    $"Quest '{quest.Id}' has a null Steps collection.");

            ValidateUniqueIds(
                quest.ChildQuestIds,
                $"Child quests of '{quest.Id}'");

            ValidateUniqueIds(
                quest.PrerequisiteQuestIds,
                $"Prerequisites of '{quest.Id}'");
        }

        private void ValidateQuestHierarchy(QuestDefinition quest)
        {
            if (!string.IsNullOrWhiteSpace(quest.ParentQuestId))
            {
                if (!quests.TryGetValue(
                        quest.ParentQuestId,
                        out QuestDefinition parent))
                {
                    throw new InvalidOperationException(
                        $"Quest '{quest.Id}' references missing parent " +
                        $"'{quest.ParentQuestId}'.");
                }

                if (!parent.ChildQuestIds.Contains(quest.Id))
                {
                    throw new InvalidOperationException(
                        $"Parent quest '{parent.Id}' does not list " +
                        $"'{quest.Id}' as a child.");
                }
            }

            foreach (string childId in quest.ChildQuestIds)
            {
                if (!quests.TryGetValue(
                        childId,
                        out QuestDefinition child))
                {
                    throw new InvalidOperationException(
                        $"Quest '{quest.Id}' references missing child " +
                        $"'{childId}'.");
                }

                if (child.ParentQuestId != quest.Id)
                {
                    throw new InvalidOperationException(
                        $"Child quest '{childId}' has an inconsistent " +
                        "parent reference.");
                }
            }

            foreach (string prerequisiteId in quest.PrerequisiteQuestIds)
            {
                if (string.IsNullOrWhiteSpace(prerequisiteId) ||
                    prerequisiteId == quest.Id ||
                    !quests.ContainsKey(prerequisiteId))
                {
                    throw new InvalidOperationException(
                        $"Quest '{quest.Id}' has an invalid prerequisite " +
                        $"'{prerequisiteId}'.");
                }
            }
        }

        private void ValidateQuestSteps(QuestDefinition quest)
        {
            var stepIds = new HashSet<string>();

            foreach (QuestStepDefinition step in quest.Steps)
            {
                if (step == null)
                    throw new InvalidOperationException(
                        $"Quest '{quest.Id}' contains a null step.");

                if (string.IsNullOrWhiteSpace(step.Id) ||
                    !stepIds.Add(step.Id))
                {
                    throw new InvalidOperationException(
                        $"Quest '{quest.Id}' contains an invalid or duplicate step ID.");
                }

                if (step.Objectives == null ||
                    step.Objectives.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"Step '{step.Id}' in quest '{quest.Id}' has no objectives.");
                }

                if (!Enum.IsDefined(
                        typeof(ObjectiveCompletionPolicy),
                        step.CompletionPolicy))
                {
                    throw new InvalidOperationException(
                        $"Step '{step.Id}' has an invalid completion policy.");
                }

                var objectiveIds = new HashSet<string>();

                foreach (QuestObjectiveDefinition objective in step.Objectives)
                {
                    if (objective == null)
                        throw new InvalidOperationException(
                            $"Step '{step.Id}' contains a null objective.");

                    if (string.IsNullOrWhiteSpace(objective.Id) ||
                        !objectiveIds.Add(objective.Id))
                    {
                        throw new InvalidOperationException(
                            $"Step '{step.Id}' contains an invalid or duplicate objective ID.");
                    }

                    if (objective.RequiredCount <= 0)
                    {
                        throw new InvalidOperationException(
                            $"Objective '{objective.Id}' has an invalid RequiredCount.");
                    }

                    if (string.IsNullOrWhiteSpace(objective.EventType))
                    {
                        throw new InvalidOperationException(
                            $"Objective '{objective.Id}' has no EventType.");
                    }

                    if (string.IsNullOrWhiteSpace(objective.TargetId))
                    {
                        throw new InvalidOperationException(
                            $"Objective '{objective.Id}' has no TargetId.");
                    }

                    if (!Enum.IsDefined(
                            typeof(PastEventPolicy),
                            objective.PastEventPolicy))
                    {
                        throw new InvalidOperationException(
                            $"Objective '{objective.Id}' has an invalid PastEventPolicy.");
                    }
                }
            }
        }

        private void ValidateCompletionPolicy(QuestDefinition quest)
        {
            bool hasSteps = quest.Steps.Count > 0;
            bool hasChildren = quest.ChildQuestIds.Count > 0;

            switch (quest.CompletionPolicy)
            {
                case QuestCompletionPolicy.Manual:
                    break;

                case QuestCompletionPolicy.AllStepsCompleted:
                    if (!hasSteps)
                    {
                        throw new InvalidOperationException(
                            $"Quest '{quest.Id}' requires at least one step.");
                    }
                    break;

                case QuestCompletionPolicy.AllChildrenCompleted:
                    if (!hasChildren)
                    {
                        throw new InvalidOperationException(
                            $"Quest '{quest.Id}' requires at least one child.");
                    }
                    break;

                case QuestCompletionPolicy.AllStepsAndChildrenCompleted:
                    if (!hasSteps || !hasChildren)
                    {
                        throw new InvalidOperationException(
                            $"Quest '{quest.Id}' requires steps and children.");
                    }
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Quest '{quest.Id}' has an invalid completion policy.");
            }
        }

        private void ValidateQuestEnums(QuestDefinition quest)
        {
            if (!Enum.IsDefined(
                    typeof(QuestActivationPolicy),
                    quest.ActivationPolicy))
            {
                throw new InvalidOperationException(
                    $"Quest '{quest.Id}' has an invalid activation policy.");
            }

            if (!Enum.IsDefined(
                    typeof(QuestCompletionPolicy),
                    quest.CompletionPolicy))
            {
                throw new InvalidOperationException(
                    $"Quest '{quest.Id}' has an invalid completion policy.");
            }
        }

        private void ValidateQuestLine(QuestLineDefinition line)
        {
            if (line == null)
                throw new InvalidOperationException(
                    "Quest line collection contains a null definition.");

            if (string.IsNullOrWhiteSpace(line.Id))
                throw new InvalidOperationException(
                    "Quest line has an empty ID.");

            if (line.RootQuestIds == null)
                throw new InvalidOperationException(
                    $"Quest line '{line.Id}' has a null RootQuestIds collection.");

            ValidateUniqueIds(
                line.RootQuestIds,
                $"Root quests of '{line.Id}'");

            if (!Enum.IsDefined(
                    typeof(QuestLineType),
                    line.Type))
            {
                throw new InvalidOperationException(
                    $"Quest line '{line.Id}' has an invalid type.");
            }

            foreach (string rootQuestId in line.RootQuestIds)
            {
                if (!quests.TryGetValue(
                        rootQuestId,
                        out QuestDefinition rootQuest))
                {
                    throw new InvalidOperationException(
                        $"Quest line '{line.Id}' references missing root " +
                        $"quest '{rootQuestId}'.");
                }

                if (!string.IsNullOrWhiteSpace(rootQuest.ParentQuestId))
                {
                    throw new InvalidOperationException(
                        $"Quest '{rootQuestId}' is listed as a root quest " +
                        "but has a parent.");
                }
            }
        }

        private void ValidateUniqueIds(
            IEnumerable<string> ids,
            string collectionName)
        {
            var uniqueIds = new HashSet<string>();

            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id) ||
                    !uniqueIds.Add(id))
                {
                    throw new InvalidOperationException(
                        $"{collectionName} contains an empty or duplicate ID.");
                }
            }
        }

        private void ValidateNoHierarchyCycles()
        {
            foreach (QuestDefinition quest in quests.Values)
            {
                var visited = new HashSet<string>();

                string currentId = quest.Id;

                while (!string.IsNullOrWhiteSpace(currentId))
                {
                    if (!visited.Add(currentId))
                    {
                        throw new InvalidOperationException(
                            $"Quest hierarchy contains a cycle at '{currentId}'.");
                    }

                    if (!quests.TryGetValue(
                            currentId,
                            out QuestDefinition current))
                        break;

                    currentId = current.ParentQuestId;
                }
            }
        }

        private void ValidateNoPrerequisiteCycles()
        {
            var visited = new HashSet<string>();
            var active = new HashSet<string>();

            foreach (QuestDefinition quest in quests.Values)
            {
                ValidatePrerequisiteCycle(
                    quest.Id,
                    visited,
                    active);
            }
        }

        private void ValidatePrerequisiteCycle(
            string questId,
            HashSet<string> visited,
            HashSet<string> active)
        {
            if (active.Contains(questId))
            {
                throw new InvalidOperationException(
                    $"Prerequisite dependency cycle detected at '{questId}'.");
            }

            if (visited.Contains(questId))
                return;

            active.Add(questId);

            QuestDefinition quest = quests[questId];

            foreach (string prerequisiteId in quest.PrerequisiteQuestIds)
            {
                ValidatePrerequisiteCycle(
                    prerequisiteId,
                    visited,
                    active);
            }

            active.Remove(questId);
            visited.Add(questId);
        }

        // Guards

        private void EnsureInitialized()
        {
            if (!isInitialized)
                throw new InvalidOperationException(
                    "MissionProgressionService has not been initialized.");
        }

        private void EnsureNotInitialized()
        {
            if (isInitialized)
                throw new InvalidOperationException(
                    "Cannot register quest definitions after initialization.");
        }

        private void NotifyStepObjectivesActivated(string questId, string stepId)
        {
            QuestDefinition questDefinition = quests[questId];

            QuestStepDefinition stepDefinition =
                questDefinition.Steps.FirstOrDefault(
                    step => step.Id == stepId);

            if (stepDefinition == null)
                return;

            foreach (QuestObjectiveDefinition objective in stepDefinition.Objectives)
            {
                ObjectiveActivated?.Invoke(
                    new QuestObjectiveActivation(
                        questId,
                        stepId,
                        objective.Id,
                        objective.EventType,
                        objective.TargetId,
                        objective.RequiredCount,
                        objective.PastEventPolicy));
            }
        }
    }
}
