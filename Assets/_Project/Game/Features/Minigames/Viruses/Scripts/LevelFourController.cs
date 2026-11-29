using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class LevelFourController : MonoBehaviour, ILevel
    {
        [SerializeField] private VirusesGameManager gameManager;
        [SerializeField] private GameObject cursor;
        [SerializeField] private GameObject mainCamera;

        [SerializeField] private GameObject spawn;
        [SerializeField] private GameObject spawnCamera;
        [SerializeField] private float scaleCamera;

        [SerializeField] private GameObject trigger;
        [SerializeField] private RotationSquare rotationSquare;

        public void Initialize(GameObject curosr, GameObject mainCamera, VirusesGameManager gameManager)
        {
            this.cursor = curosr;
            this.gameManager = gameManager;
            this.mainCamera = mainCamera;
        }

        public void StartLevel()
        {
            cursor.transform.position = spawn.transform.position;
            mainCamera.transform.position = spawnCamera.transform.position;
            mainCamera.GetComponent<Camera>().orthographicSize = scaleCamera;
        }

        public void RevertLevel()
        {
            rotationSquare.DeleteSquares();
            ResetTrigger();
            rotationSquare.SpawnSquares();
            cursor.transform.position = spawn.transform.position;
        }

        public void CompleteLevel()
        {
            gameManager.NextLevel();
        }

        private void ResetTrigger()
        {
            for (int i = 0; i < trigger.transform.childCount; i++)
            {
                Transform child = trigger.transform.GetChild(i);
                child.GetComponent<ProximityTrigger>().isActive = false;
            }
        }
    }
}
