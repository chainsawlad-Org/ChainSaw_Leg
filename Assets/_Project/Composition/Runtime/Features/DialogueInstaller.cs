
using ChainSawLeg.Coordination.Runtime;
using ChainSawLeg.Features.Dialogue;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class DialogueInstaller : Installer<DialogueInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<DialogueJsonReader>()
                .AsSingle();

            Container.Bind<DialogueValidator>()
                .AsSingle();

            Container.Bind<DialogueBuilder>()
                .AsSingle();

            Container.Bind<DialogueImporter>()
                .AsSingle();

            Container.BindInterfacesAndSelfTo<DialogueDatabaseService>()
                .AsSingle();

            Container.BindInterfacesAndSelfTo<DialogueOutcomeExecutor>()
                .AsSingle();

            Container.BindInterfacesAndSelfTo<DialogueRunnerFactory>()
                .AsSingle();

            Container.BindInterfacesAndSelfTo<DialogueManager>()
                .AsSingle();

            Container.Bind<NPCDialogueRuntimeStateStore>()
                .AsSingle();

            Container.Bind<NPCDialogueConditionEvaluator>()
                .AsSingle();

            Container.Bind<NPCDialogueRuleSelector>()
                .AsSingle();

            Container.BindInterfacesAndSelfTo<NPCDialogueCoordinator>()
                .AsSingle()
                .NonLazy();

            Container.BindInterfacesAndSelfTo<DialogueCompletionEventPublisher>()
                .AsSingle()
                .NonLazy();
        }
    }
}
