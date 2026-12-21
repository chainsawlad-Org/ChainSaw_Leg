using System;
using ChainSawLeg.Features.Dialogue;

namespace ChainSawLeg.Application
{
    public sealed class DialogueBubbleInputRouterRegistry
    {
        private DialogueBubbleInputRouter currentRouter;

        public bool HasRouter => currentRouter != null;

        public void Register(DialogueBubbleInputRouter router)
        {
            if (router == null)
            {
                throw new ArgumentNullException(nameof(router));
            }

            currentRouter = router;
        }

        public void Unregister(DialogueBubbleInputRouter router)
        {
            if (router == null)
                return;

            if (!ReferenceEquals(currentRouter, router))
                return;

            currentRouter = null;
        }

        public DialogueBubbleInputRouter GetRequired()
        {
            if (currentRouter == null)
            {
                throw new InvalidOperationException(
                    "DialogueBubbleInputRouter is not registered. " +
                    "Make sure the current scene has registered its router.");
            }

            return currentRouter;
        }
    }
}