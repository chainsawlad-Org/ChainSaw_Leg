using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class VirusesGameManager : MonoBehaviour
    {
        [SerializeField] private ILevel[] levels;
        [SerializeField] private int indexLevel = 0;

        private void Start()
        {
            levels[indexLevel].StartLevel();
        }

        public void Initialize(ILevel[] levels)
        {
            this.levels = levels;
        }

        public void NextLevel()
        {
            indexLevel++;
            levels[indexLevel].StartLevel();
        }

        public void LevelRevert()
        {
            levels[indexLevel].RevertLevel();
        }

        public void FinishLevel()
        {
            levels[indexLevel].CompleteLevel();
        }

        public void FinishMinigame()
        {
            indexLevel = 0;
            levels[indexLevel].StartLevel();
        }
    }
}
