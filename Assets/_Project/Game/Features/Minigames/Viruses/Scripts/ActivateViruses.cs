using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class ActivateViruses : MonoBehaviour
    {
        [SerializeField] private LevelOneController levelOneController;

        public void Activate()
        {
            levelOneController.ActivateViruses();
        }
    }
}
