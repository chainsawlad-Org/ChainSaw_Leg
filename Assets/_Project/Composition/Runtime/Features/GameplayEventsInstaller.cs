using ChainSawLeg.Game.Shared;
using ChainSawLeg.Infrastructure;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class GameplayEventsInstaller : Installer<GameplayEventsInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<GameplayEventHistory>()
                .AsSingle();

            Container.Bind<IGameplayEventHistory>()
                .FromResolveGetter<GameplayEventHistory>(history => history)
                .AsSingle();

            Container.Bind<IGameplayEventDiagnostics>()
                .To<GameplayEventDiagnostics>()
                .AsSingle();

            Container.Bind<GameplayEventBus>()
                .AsSingle();

            Container.Bind<IGameplayEventPublisher>()
                .FromResolveGetter<GameplayEventBus>(bus => bus)
                .AsSingle();

            Container.Bind<IGameplayEventSubscriber>()
                .FromResolveGetter<GameplayEventBus>(bus => bus)
                .AsSingle();
        }
    }
}