using ChainSawLeg.Application;
using ChainSawLeg.Game.Shared;
using Zenject;

namespace ChainSawLeg.Composition
{
    public class StartupRegistryInstaller : IInitializable
    {
        private readonly StartupPhaseRegistry registry;

        public StartupRegistryInstaller(StartupPhaseRegistry startupPhaseRegistry)
        {
            this.registry = startupPhaseRegistry;
        }

        public void Initialize()
        {
            registry.Register<MainMenuPhase>(SceneNames.MainMenu);
            registry.Register<ExplorationPhase>(SceneNames.World);
            registry.Register<MiniGamePhase>(SceneNames.Viruses);
        }
    }
}
