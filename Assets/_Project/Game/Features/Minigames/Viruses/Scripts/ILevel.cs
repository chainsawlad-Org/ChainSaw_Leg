
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public interface ILevel
    {
        void Initialize(GameObject cursor, GameObject mainCamera, VirusesGameManager gameManager);
        void StartLevel();
        void RevertLevel();
        void CompleteLevel();

    }
}
