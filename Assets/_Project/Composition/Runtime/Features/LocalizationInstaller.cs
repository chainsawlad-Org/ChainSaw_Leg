using ChainSawLeg.Game.Shared;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class LocalizationInstaller : Installer<LocalizationInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<LocalizationJsonReader>()
                .AsSingle();

            Container.Bind<LocalizationValidator>()
                .AsSingle();

            Container.Bind<LocalizationBuilder>()
                .AsSingle();

            Container.Bind<LocalizationImporter>()
                .AsSingle();

            Container.BindInterfacesAndSelfTo<LanguageService>()
                .AsSingle();

            Container.BindInterfacesAndSelfTo<LocalizationService>()
                .AsSingle();
        }
    }
}