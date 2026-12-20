using ChainSawLeg.Application;
using ChainSawLeg.Features.Dialogue;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class DialogueViewInitializer : IInitializable
    {
        private readonly DialogueViewRegistry registry;
        private readonly DialogueUI_RPG dialogueUI;

        public DialogueViewInitializer(
            DialogueViewRegistry registry,
            DialogueUI_RPG dialogueUI)
        {
            this.registry = registry;
            this.dialogueUI = dialogueUI;
        }

        public void Initialize()
        {
            registry.Register(dialogueUI);
        }
    }
}