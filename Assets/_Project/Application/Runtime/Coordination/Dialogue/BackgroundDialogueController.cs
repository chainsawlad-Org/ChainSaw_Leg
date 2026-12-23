
using System;
using System.Collections.Generic;
using ChainSawLeg.Features.Dialogue;

namespace ChainSawLeg.Coordination.Runtime
{
    public sealed class BackgroundDialogueController : IDisposable
    {
        private readonly IDialogueManager dialogueManager;
        private readonly IBackgroundDialoguePresenter presenter;
        private readonly BackgroundDialogueAdvancer advancer;

        private readonly HashSet<DialogueSession> ownedSessions = new();

        private bool isDisposed;

        public event Action<DialogueSession> SessionEnded;

        public BackgroundDialogueController(
            IDialogueManager dialogueManager,
            IBackgroundDialoguePresenter presenter,
            BackgroundDialogueAdvancer advancer)
        {
            this.dialogueManager = dialogueManager
                ?? throw new ArgumentNullException(nameof(dialogueManager));

            this.presenter = presenter
                ?? throw new ArgumentNullException(nameof(presenter));

            this.advancer = advancer
                ?? throw new ArgumentNullException(nameof(advancer));

            dialogueManager.SessionEnded += OnSessionEnded;
        }

        public DialogueStartResult TryStart(string dialogueId)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(
                    nameof(BackgroundDialogueController));
            }

            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                throw new ArgumentException(
                    "Dialogue ID cannot be empty.",
                    nameof(dialogueId));
            }

            DialogueSessionRequest request =
                new DialogueSessionRequest(
                    dialogueId,
                    DialogueFormat.Bubble,
                    DialoguePriority.Background,
                    InputBlockChannels.None);

            DialogueStartResult result =
                dialogueManager.TryStart(request);

            if (!result.Success || result.Session == null)
                return result;

            DialogueSession session = result.Session;

            if (!IsSessionActive(session))
                return result;

            ownedSessions.Add(session);

            bool isBound = presenter.TryBindSession(session);

            if (!isBound)
            {
                dialogueManager.EndSession(
                    session,
                    DialogueEndReason.Cancelled);

                return result;
            }

            advancer.Start(session);

            return result;
        }

        public bool TryStop(
            DialogueSession session,
            DialogueEndReason reason = DialogueEndReason.Cancelled)
        {
            if (isDisposed || session == null)
                return false;

            if (!ownedSessions.Contains(session))
                return false;

            if (reason == DialogueEndReason.None ||
                reason == DialogueEndReason.Completed)
            {
                throw new ArgumentException(
                    "TryStop requires an interruption or cancellation reason.",
                    nameof(reason));
            }

            if (IsSessionActive(session))
            {
                dialogueManager.EndSession(session, reason);
            }
            else
            {
                OnSessionEnded(session);
            }

            return true;
        }

        private void OnSessionEnded(DialogueSession session)
        {
            if (session == null ||
                !ownedSessions.Remove(session))
            {
                return;
            }

            presenter.UnbindSession(session);

            SessionEnded?.Invoke(session);
        }

        private bool IsSessionActive(DialogueSession session)
        {
            foreach (DialogueSession activeSession
                     in dialogueManager.ActiveSessions)
            {
                if (activeSession == session)
                    return true;
            }

            return false;
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;

            dialogueManager.SessionEnded -= OnSessionEnded;

            var sessions = new List<DialogueSession>(ownedSessions);

            foreach (DialogueSession session in sessions)
            {
                if (IsSessionActive(session))
                {
                    dialogueManager.EndSession(
                        session,
                        DialogueEndReason.Cancelled);
                }

                presenter.UnbindSession(session);
            }

            ownedSessions.Clear();
            SessionEnded = null;
        }
    }
}
