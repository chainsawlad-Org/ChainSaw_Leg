using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using ChainSawLeg.Features.Dialogue;

namespace ChainSawLeg.Coordination.Runtime
{
    public sealed class BackgroundDialogueAdvancer : IDisposable
    {
        private const int PollingIntervalMilliseconds = 50;

        private readonly IDialogueManager dialogueManager;
        private readonly IBackgroundDialoguePresenter presenter;

        private readonly TimeSpan pageDelay =
            TimeSpan.FromSeconds(0.6f);

        private readonly Dictionary<DialogueSession, CancellationTokenSource>
            activeAdvances = new();

        private bool isDisposed;

        public BackgroundDialogueAdvancer(
            IDialogueManager dialogueManager,
            IBackgroundDialoguePresenter presenter)
        {
            this.dialogueManager = dialogueManager
                ?? throw new ArgumentNullException(nameof(dialogueManager));

            this.presenter = presenter
                ?? throw new ArgumentNullException(nameof(presenter));

            dialogueManager.SessionEnded += OnSessionEnded;
        }

        public void Start(DialogueSession session)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(
                    nameof(BackgroundDialogueAdvancer));
            }

            if (session == null)
                throw new ArgumentNullException(nameof(session));

            if (session.Priority != DialoguePriority.Background)
            {
                throw new ArgumentException(
                    "Only Background sessions can be advanced.",
                    nameof(session));
            }

            if (activeAdvances.ContainsKey(session))
                return;

            if (!IsSessionActive(session))
                return;

            if (!presenter.IsPresentationReady(session))
            {
                dialogueManager.EndSession(
                    session,
                    DialogueEndReason.Cancelled);

                return;
            }

            CancellationTokenSource cancellation =
                new CancellationTokenSource();

            activeAdvances.Add(session, cancellation);

            AdvanceAsync(
                session,
                cancellation.Token).Forget();
        }

        private async UniTask AdvanceAsync(
            DialogueSession session,
            CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (!IsSessionActive(session))
                        return;

                    DialogueRuntimeState state =
                        session.Runner.State;

                    if (state == DialogueRuntimeState.AwaitingChoice)
                    {
                        dialogueManager.EndSession(
                            session,
                            DialogueEndReason.Cancelled);

                        return;
                    }

                    if (state == DialogueRuntimeState.Ended ||
                        state == DialogueRuntimeState.Idle)
                    {
                        return;
                    }

                    if (state != DialogueRuntimeState.AwaitingInput)
                    {
                        await UniTask.Delay(
                            PollingIntervalMilliseconds,
                            cancellationToken: cancellationToken);

                        continue;
                    }

                    if (!presenter.IsPresentationReady(session))
                    {
                        dialogueManager.EndSession(
                            session,
                            DialogueEndReason.Cancelled);

                        return;
                    }

                    // Ждём завершения Typewriter.
                    while (presenter.IsTyping(session))
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        if (!IsSessionActive(session))
                            return;

                        if (!presenter.IsPresentationReady(session))
                        {
                            dialogueManager.EndSession(
                                session,
                                DialogueEndReason.Cancelled);

                            return;
                        }

                        await UniTask.Delay(
                            PollingIntervalMilliseconds,
                            cancellationToken: cancellationToken);
                    }

                    if (!IsSessionActive(session))
                        return;

                    if (!presenter.IsPresentationReady(session))
                    {
                        dialogueManager.EndSession(
                            session,
                            DialogueEndReason.Cancelled);

                        return;
                    }

                    await UniTask.Delay(
                        pageDelay,
                        cancellationToken: cancellationToken);

                    if (!IsSessionActive(session))
                        return;

                    if (!presenter.IsPresentationReady(session))
                    {
                        dialogueManager.EndSession(
                            session,
                            DialogueEndReason.Cancelled);

                        return;
                    }

                    if (presenter.HasNextPage(session))
                    {
                        presenter.ShowNextPage(session);
                        continue;
                    }

                    session.Runner.Continue();
                }
            }
            catch (OperationCanceledException)
            {
                // Нормальная ситуация при завершении или прерывании сессии.
            }
            finally
            {
                RemoveAdvance(session);
            }
        }

        private bool IsSessionActive(DialogueSession session)
        {
            if (session == null)
                return false;

            foreach (DialogueSession activeSession
                     in dialogueManager.ActiveSessions)
            {
                if (activeSession == session)
                    return true;
            }

            return false;
        }

        private void OnSessionEnded(DialogueSession session)
        {
            CancelAdvance(session);
        }

        private void CancelAdvance(DialogueSession session)
        {
            if (session == null)
                return;

            if (!activeAdvances.TryGetValue(
                    session,
                    out CancellationTokenSource cancellation))
            {
                return;
            }

            activeAdvances.Remove(session);

            cancellation.Cancel();
            cancellation.Dispose();
        }

        private void RemoveAdvance(DialogueSession session)
        {
            if (!activeAdvances.TryGetValue(
                    session,
                    out CancellationTokenSource cancellation))
            {
                return;
            }

            activeAdvances.Remove(session);
            cancellation.Dispose();
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;

            dialogueManager.SessionEnded -= OnSessionEnded;

            List<DialogueSession> sessions =
                new List<DialogueSession>(activeAdvances.Keys);

            foreach (DialogueSession session in sessions)
                CancelAdvance(session);
        }
    }
}