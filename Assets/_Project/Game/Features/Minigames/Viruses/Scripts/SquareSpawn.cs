using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class SquareSpawn : MonoBehaviour
    {
        [SerializeField] private GameObject square;
        [SerializeField] private float timer;
        private float time = 0f;
        public bool isActive;

        private List<GameObject> squares = new List<GameObject>();

        private void Update()
        {
            if (isActive)
            {
                time += Time.deltaTime;
                if (time > timer)
                {
                    Spawn();
                    time = 0f;
                }
            }
        }

        public void Spawn()
        {
            GameObject currentSquare = Instantiate(square, transform.position, Quaternion.identity);
            squares.Add(currentSquare);
        }

        public void DeleteSquares()
        {
            if (squares.Count > 0)
            {
                foreach (GameObject obj in squares)
                {
                    Destroy(obj);
                }
                squares.Clear();
            }
        }
    }
}
