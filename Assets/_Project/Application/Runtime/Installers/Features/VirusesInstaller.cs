using ChainSawLeg.Composition;
using ChainSawLeg.Features.Minigames;
using UnityEngine;
using Zenject;

public class VirusesInstaller : MonoInstaller
{
    [SerializeField] private VirusesGameManager gameManager;
    [SerializeField] private LevelOneController levelOneController;
    [SerializeField] private LevelTwoController levelTwoController;
    [SerializeField] private LevelThreeController levelThreeController;
    [SerializeField] private LevelFourController levelFourController;
    [SerializeField] private LevelFiveController levelFiveController;

    [SerializeField] private CursorContoll cursorContoll;
    [SerializeField] private GameObject cursor;
    [SerializeField] private GameObject mainCamera;
    public override void InstallBindings()
    {
        Container.Bind<VirusesGameManager>()
                .FromInstance(gameManager)
                .AsSingle();

        Container.Bind<LevelOneController>()
                .FromInstance(levelOneController)
                .AsSingle();

        Container.Bind<LevelTwoController>()
                .FromInstance(levelTwoController)
                .AsSingle();

        Container.Bind<LevelThreeController>()
                .FromInstance(levelThreeController)
                .AsSingle();

        Container.Bind<LevelFourController>()
                .FromInstance(levelFourController)
                .AsSingle();

        Container.Bind<LevelFiveController>()
                .FromInstance(levelFiveController)
                .AsSingle();

        Container.Bind<CursorContoll>()
                .FromInstance(cursorContoll)
                .AsSingle();

        Container.Bind<GameObject>()
                .WithId("Cursor")
                .FromInstance(cursor)
                .AsCached();

        Container.Bind<GameObject>()
                .WithId("MainCamera")
                .FromInstance(mainCamera)
                .AsCached();

        Container.BindInterfacesTo<VirusesComposition>()
                .AsSingle()
                .NonLazy();
    }
}