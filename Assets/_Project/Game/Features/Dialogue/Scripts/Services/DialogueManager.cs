
using System;
using System.Collections.Generic;
using System.Linq;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueManager : IDialogueManager
    {
        private const string PlayerId = "Misty";

        private readonly IDialogueDatabase dialogueDatabase;
        private readonly IDialogueRunnerFactory runnerFactory;
        private readonly IGameplayInputBlockService inputBlockService;

        private readonly List<DialogueSession> activeSessions = new();

        private readonly HashSet<DialogueSession> acquiredInputBlocks = new();

        private readonly Dictionary<DialogueSession, Action<Dialogue>>
            runnerEndHandlers = new();

        public IReadOnlyCollection<DialogueSession> ActiveSessions =>
            activeSessions.ToArray();

        public event Action<DialogueSession> SessionEnded;

        public DialogueManager(
            IDialogueDatabase dialogueDatabase,
            IDialogueRunnerFactory runnerFactory,
            IGameplayInputBlockService inputBlockService)
        {
            this.dialogueDatabase = dialogueDatabase
                ?? throw new ArgumentNullException(nameof(dialogueDatabase));

            this.runnerFactory = runnerFactory
                ?? throw new ArgumentNullException(nameof(runnerFactory));

            this.inputBlockService = inputBlockService
                ?? throw new ArgumentNullException(nameof(inputBlockService));
        }

        public DialogueStartResult TryStart(DialogueSessionRequest request)
        {
            if (!IsRequestValid(request))
            {
                return DialogueStartResult.Rejected(
                    DialogueStartFailure.InvalidRequest);
            }

            if (!dialogueDatabase.TryGetDialogue(
                    request.DialogueId,
                    out Dialogue dialogue))
            {
                return DialogueStartResult.Rejected(
                    DialogueStartFailure.DialogueNotFound);
            }

            DialogueStartFailure conflict = ResolveConflicts(request);

            if (conflict != DialogueStartFailure.None)
                return DialogueStartResult.Rejected(conflict);

            IReadOnlyCollection<string> participants =
                CollectParticipants(dialogue, request.Priority);

            conflict = CheckParticipantConflicts(
                request,
                participants);

            if (conflict != DialogueStartFailure.None)
                return DialogueStartResult.Rejected(conflict);

            ResolveConflictingSessions(
                request,
                participants);

            return CreateSession(request, participants);
        }

        public void EndSession(
            DialogueSession session,
            DialogueEndReason reason)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));

            if (reason == DialogueEndReason.None ||
                reason == DialogueEndReason.Completed)
            {
                throw new ArgumentException(
                    "Use Completed only when the Runner ends naturally.",
                    nameof(reason));
            }

            if (!activeSessions.Contains(session))
                return;

            BeginSessionEnding(session, reason);

            if (session.Runner.CurrentDialogue != null)
            {
                session.Runner.Stop();
            }
            else
            {
                FinalizeSession(session);
            }
        }

        public void CancelAll()
        {
            DialogueSession[] sessions = activeSessions.ToArray();

            foreach (DialogueSession session in sessions)
            {
                EndSession(
                    session,
                    DialogueEndReason.Cancelled);
            }
        }

        private bool IsRequestValid(DialogueSessionRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.DialogueId))
            {
                return false;
            }

            return Enum.IsDefined(
                       typeof(DialogueFormat),
                       request.Format) &&
                   Enum.IsDefined(
                       typeof(DialoguePriority),
                       request.Priority);
        }

        private DialogueStartFailure ResolveConflicts(
            DialogueSessionRequest request)
        {
            bool hasUiSession = activeSessions.Any(
                session => session.Format == DialogueFormat.UI);

            bool hasStorySession = activeSessions.Any(
                session => session.Priority == DialoguePriority.Story);

            if (request.Format == DialogueFormat.UI)
            {
                if (hasUiSession)
                    return DialogueStartFailure.UiDialogueAlreadyActive;

                if (hasStorySession)
                    return DialogueStartFailure.StoryDialogueAlreadyActive;

                return DialogueStartFailure.None;
            }

            if (hasUiSession)
                return DialogueStartFailure.UiDialogueAlreadyActive;

            if (request.Priority == DialoguePriority.Background)
            {
                if (hasStorySession)
                {
                    return DialogueStartFailure.BackgroundDialogueBlocked;
                }

                // Background может работать параллельно с Player.
                return DialogueStartFailure.None;
            }

            if (request.Priority == DialoguePriority.Player &&
                hasStorySession)
            {
                return DialogueStartFailure.StoryDialogueAlreadyActive;
            }

            if (request.Priority == DialoguePriority.Story &&
                hasStorySession)
            {
                return DialogueStartFailure.StoryDialogueAlreadyActive;
            }

            return DialogueStartFailure.None;
        }

        private IReadOnlyCollection<string> CollectParticipants(
            Dialogue dialogue,
            DialoguePriority priority)
        {
            HashSet<string> participants = new HashSet<string>(
                StringComparer.Ordinal);

            foreach (DialogueNode node in dialogue.Nodes.Values)
            {
                if (!string.IsNullOrWhiteSpace(node.SpeakerId))
                    participants.Add(node.SpeakerId);
            }

            if (priority == DialoguePriority.Player ||
                priority == DialoguePriority.Story)
            {
                participants.Add(PlayerId);
            }

            return participants.ToArray();
        }

        private DialogueStartFailure CheckParticipantConflicts(
            DialogueSessionRequest request,
            IReadOnlyCollection<string> participants)
        {
            if (request.Format == DialogueFormat.UI)
                return DialogueStartFailure.None;

            // Story прерывает все Player и Background.
            // Поэтому проверка пересечения участников ему не нужна.
            if (request.Priority == DialoguePriority.Story)
                return DialogueStartFailure.None;

            HashSet<string> participantSet = new HashSet<string>(
                participants,
                StringComparer.Ordinal);

            foreach (DialogueSession session in activeSessions)
            {
                bool hasOverlap = session.Participants.Any(
                    participant => participantSet.Contains(participant));

                if (!hasOverlap)
                    continue;

                bool canInterruptBackground =
                    request.Priority == DialoguePriority.Player &&
                    session.Priority == DialoguePriority.Background;

                if (canInterruptBackground)
                    continue;

                return DialogueStartFailure.ParticipantBusy;
            }

            return DialogueStartFailure.None;
        }

        private void ResolveConflictingSessions(
            DialogueSessionRequest request,
            IReadOnlyCollection<string> participants)
        {
            DialogueSession[] sessionsToInterrupt;

            if (request.Format == DialogueFormat.UI)
            {
                sessionsToInterrupt = activeSessions
                    .Where(session => session.Format == DialogueFormat.Bubble)
                    .ToArray();
            }
            else if (request.Priority == DialoguePriority.Story)
            {
                sessionsToInterrupt = activeSessions
                    .Where(session =>
                        session.Priority == DialoguePriority.Player ||
                        session.Priority == DialoguePriority.Background)
                    .ToArray();
            }
            else if (request.Priority == DialoguePriority.Player)
            {
                HashSet<string> participantSet = new HashSet<string>(
                    participants,
                    StringComparer.Ordinal);

                sessionsToInterrupt = activeSessions
                    .Where(session =>
                        session.Priority == DialoguePriority.Background &&
                        session.Participants.Any(
                            participant => participantSet.Contains(participant)))
                    .ToArray();
            }
            else
            {
                sessionsToInterrupt = Array.Empty<DialogueSession>();
            }

            foreach (DialogueSession session in sessionsToInterrupt)
            {
                EndSession(
                    session,
                    DialogueEndReason.Interrupted);
            }
        }

        private DialogueStartResult CreateSession(
            DialogueSessionRequest request,
            IReadOnlyCollection<string> participants)
        {
            IDialogueRunner runner = runnerFactory.Create();

            InputBlockChannels blockedChannels =
                request.BlockedInputChannels;

            DialogueSession session = new DialogueSession(
                Guid.NewGuid(),
                request.DialogueId,
                request.Format,
                request.Priority,
                runner,
                participants,
                blockedChannels,
                request.NPCId);

            Action<Dialogue> endHandler = dialogue =>
                OnDialogueEnded(session);

            runnerEndHandlers.Add(session, endHandler);
            runner.DialogueEnded += endHandler;

            activeSessions.Add(session);

            try
            {
                if (blockedChannels != InputBlockChannels.None)
                {
                    inputBlockService.AcquireBlock(blockedChannels);
                    acquiredInputBlocks.Add(session);
                }

                session.MarkRunning();

                runner.Start(request.DialogueId);

                return DialogueStartResult.Started(session);
            }
            catch
            {
                BeginSessionEnding(
                    session,
                    DialogueEndReason.Cancelled);

                try
                {
                    if (runner.CurrentDialogue != null)
                        runner.Stop();
                }
                finally
                {
                    if (activeSessions.Contains(session))
                        FinalizeSession(session);
                }

                throw;
            }
        }

        private void OnDialogueEnded(DialogueSession session)
        {
            if (!activeSessions.Contains(session))
                return;

            if (session.State != DialogueSessionState.Ending)
            {
                BeginSessionEnding(
                    session,
                    DialogueEndReason.Completed);
            }

            FinalizeSession(session);
        }

        private void BeginSessionEnding(
            DialogueSession session,
            DialogueEndReason reason)
        {
            if (session.State == DialogueSessionState.Ending ||
                session.State == DialogueSessionState.Ended)
            {
                return;
            }

            session.BeginEnding(reason);
        }

        private void FinalizeSession(DialogueSession session)
        {
            if (!activeSessions.Contains(session))
                return;

            if (session.State != DialogueSessionState.Ending)
            {
                BeginSessionEnding(
                    session,
                    DialogueEndReason.Completed);
            }

            if (runnerEndHandlers.TryGetValue(
                    session,
                    out Action<Dialogue> endHandler))
            {
                session.Runner.DialogueEnded -= endHandler;
                runnerEndHandlers.Remove(session);
            }

            if (acquiredInputBlocks.Remove(session))
            {
                inputBlockService.ReleaseBlock(
                    session.BlockedInputChannels);
            }

            session.MarkEnded();
            activeSessions.Remove(session);

            SessionEnded?.Invoke(session);
        }
    }
}
