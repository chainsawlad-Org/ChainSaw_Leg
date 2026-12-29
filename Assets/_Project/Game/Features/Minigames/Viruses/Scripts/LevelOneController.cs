using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace ChainSawLeg.Features.Minigames
{
    public class LevelOneController : MonoBehaviour, ILevel
    {
        [SerializeField] private VirusesGameManager gameManager;
        [SerializeField] private EffectController effectController;
        [SerializeField] private GameObject cursor;

        [SerializeField] private int virusesClosed;
        [SerializeField] private int maxViruses;
        [SerializeField] private GameObject virusesList;
        [SerializeField] private BoxCollider2D area;
        [SerializeField] private List<GameObject> virusesData = new List<GameObject>();

        [SerializeField] private float spawnInterval;

        private Coroutine coroutine;
        private int count;

        public void Initialize(GameObject cursor, GameObject mainCamera, VirusesGameManager gameManager)
        {
            this.cursor = cursor;
            this.gameManager = gameManager;
        }

        public void StartLevel()
        {
            //coroutine = StartCoroutine(SpawnViruses());
        }

        public void RevertLevel()
        {

        }

        public void CompleteLevel()
        {
            StopCoroutine(coroutine);
            DeleteViruses();
            effectController.CleanEffect();
            gameManager.NextLevel();
        }

        public void ChangeCount()
        {
            count++;
            
            if (count >= maxViruses)
            {
                CompleteLevel();
            }
        }

        public void ActivateViruses()
        {
            coroutine = StartCoroutine(SpawnViruses());
        }

        private Vector2 GetPosition()
        {
            Bounds bound = area.bounds;
            float x = Random.Range(bound.min.x, bound.max.x);
            float y = Random.Range(bound.min.y, bound.max.y);

            return new Vector2(x, y);
        }

        private int CheckVirusesList()
        {
            int n = virusesList.transform.childCount;
            return n;
        }

        private void DeleteViruses()
        {
            int n = CheckVirusesList();

            for (int i = 0; i < n; i++)
            {
                Destroy(virusesList.transform.GetChild(i).gameObject);
            }
        }

        private GameObject GetVirus()
        {
            if (virusesData != null)
            {
                int index = Random.Range(0, virusesData.Count - 1);

                return virusesData[index];
            }
            return null;
            
        }

        IEnumerator SpawnViruses()
        {
            effectController.ActivateGlitch();

            while (true)
            {
                if (CheckVirusesList() <= maxViruses)
                {
                    Instantiate(GetVirus(), GetPosition(), Quaternion.identity, virusesList.transform);
                }
                else
                {
                    //CompleteLevel();
                }
                    yield return new WaitForSeconds(spawnInterval);
            }
        }
    }
}
