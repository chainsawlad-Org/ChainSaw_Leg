using UnityEngine;
using System.Collections;

namespace ChainSawLeg.Features.Minigames
{
    public class LevelFiveController : MonoBehaviour, ILevel
    {
        [SerializeField] private VirusesGameManager gameManager;
        [SerializeField] private GameObject cursor;
        [SerializeField] private GameObject mainCamera;

        [SerializeField] private GameObject spawn;
        [SerializeField] private GameObject spawnCamera;
        [SerializeField] private float scaleCamera;
        [SerializeField] private CameraTrigger cameraTrigger;

        [SerializeField] private GameObject bigSquare;
        [SerializeField] private GameObject bigSquareSpawn;
        private GameObject currentBigSquare;

        [SerializeField] private GameObject bonus;
        [SerializeField] private GameObject squareSpawn;
        [SerializeField] private SwordSpawn swordSpawn;
        [SerializeField] private GameObject triggerSquare;

        [SerializeField] private GameObject screamerImage;
        [SerializeField] private float screamerDuration;
        public void Initialize(GameObject cursor, GameObject mainCamera, VirusesGameManager gameManager)
        {
            this.cursor = cursor;
            this.mainCamera = mainCamera;
            this.gameManager = gameManager;
        }
        public void StartLevel()
        {
            cursor.transform.position = spawn.transform.position;
            mainCamera.transform.position = spawnCamera.transform.position;
            mainCamera.GetComponent<Camera>().orthographicSize = scaleCamera;

            currentBigSquare = Instantiate(bigSquare, bigSquareSpawn.transform.position, Quaternion.identity);
        }

        public void RevertLevel()
        {
            cameraTrigger.StopAllCoroutines();

            cursor.transform.position = spawn.transform.position;
            mainCamera.transform.position = spawnCamera.transform.position;
            bonus.SetActive(true);

            ObjectLevelDelete();

            currentBigSquare = Instantiate(bigSquare, bigSquareSpawn.transform.position, Quaternion.identity);
            triggerSquare.SetActive(true);
        }

        public void CompleteLevel()
        {
            StartCoroutine(Screamer());
        }

        private void ObjectLevelDelete()
        {
            foreach (var spawner in squareSpawn.GetComponentsInChildren<SquareSpawn>())
            {
                spawner.isActive = false;
                spawner.DeleteSquares();
            }

            swordSpawn.SwordDelete();

            Destroy(currentBigSquare);
        }

        IEnumerator Screamer()
        {
            ObjectLevelDelete();
            screamerImage.SetActive(true);

            yield return new WaitForSeconds(screamerDuration);

            screamerImage.SetActive(false);
            gameManager.NextLevel();
        }
    }
}
