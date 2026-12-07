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
    [SerializeField] private LevelSixController levelSixController;

    [SerializeField] private CursorContoll cursorContoll;
    [SerializeField] private GameObject cursor;
    [SerializeField] private GameObject mainCamera;
    public override void InstallBindings()
    {
        Container.Bind<VirusesGameManager>()
                .FromInstance(gameManager)
                .AsSingle();

        Container.Bind<ILevel[]>()
                .FromMethod(_ => new ILevel[]
                {
                        levelOneController,
                        levelTwoController,
                        levelThreeController,
                        levelFourController,
                        levelFiveController,
                        levelSixController,
                })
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