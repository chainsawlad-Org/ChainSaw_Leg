using DG.Tweening.Core.Easing;
using System;
using UnityEngine;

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

        [SerializeField] private GameObject bigSquare;
        [SerializeField] private GameObject bigSquareSpawn;
        private GameObject currentBigSquare;
        public void Initialize(GameObject curosr, GameObject mainCamera, VirusesGameManager gameManager)
        {
            this.cursor = curosr;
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
            cursor.transform.position = spawn.transform.position;
        }

        public void CompleteLevel()
        {
            //gameManager.NextLevel();
        }
    }
}
