using ChainSawLeg.Features.Minigames;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public class VirusesComposition : IInitializable
    {
        private readonly VirusesGameManager gameManager;
        private readonly ILevel[] levels;
        private readonly CursorContoll cursorContoll;
        private readonly GameObject cursor;
        private readonly GameObject mainCamera;

        public VirusesComposition(
            VirusesGameManager gameManager,
            ILevel[] levels,
            [Inject(Id = "Cursor")] GameObject cursor,
            [Inject(Id = "MainCamera")] GameObject mainCamera,
            CursorContoll cursorContoll)
        {
            this.gameManager = gameManager;
            this.levels = levels;
            this.cursor = cursor;
            this.mainCamera = mainCamera;
            this.cursorContoll = cursorContoll;
        }

        public void Initialize()
        {
            gameManager.Initialize(levels);

            foreach (var level in levels)
            {
                level.Initialize(cursor, mainCamera, gameManager);
            }

            cursorContoll.Initialize(gameManager);
        }
    }
}
