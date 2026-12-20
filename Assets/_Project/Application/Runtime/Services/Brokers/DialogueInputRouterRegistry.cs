using System;
using ChainSawLeg.Features.Dialogue;

namespace ChainSawLeg.Application
{
    public sealed class DialogueInputRouterRegistry
    {
        private DialogueInputRouter currentRouter;

        public bool HasRouter => currentRouter != null;

        public void Register(DialogueInputRouter router)
        {
            if (router == null)
            {
                throw new ArgumentNullException(nameof(router));
            }

            currentRouter = router;
        }

        public void Unregister(DialogueInputRouter router)
        {
            if (router == null)
                return;

            if (!ReferenceEquals(currentRouter, router))
                return;

            currentRouter = null;
        }

        public DialogueInputRouter GetRequired()
        {
            if (currentRouter == null)
            {
                throw new InvalidOperationException(
                    "DialogueInputRouter is not registered. " +
                    "Make sure the current scene has registered its router.");
            }

            return currentRouter;
        }
    }
}
