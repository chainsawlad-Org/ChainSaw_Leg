using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class RotationSquare : MonoBehaviour
    {
        [SerializeField] private GameObject square;
        [SerializeField] private int squareCount;
        public float speed;
        public float radius;

        [SerializeField] private float proximitySpeed = 5f;
        [SerializeField] private float proximityTime = 4f;

        [SerializeField] private List<GameObject> squares = new List<GameObject>();
        [SerializeField] private bool isProximity;
        [SerializeField] private bool isRotation;
        private float timer = 0f;
        private void Start()
        {
            SpawnSquares();
        }

        private void Update()
        {
            if (isRotation)
            {
                transform.Rotate(0f, 0f, speed * Time.deltaTime);
            }

            if (isProximity)
            {
                timer += Time.deltaTime; 
                if (timer >= proximityTime)
                {
                    StopProximity();
                    timer = 0;
                }
            }
        }

        public void SpawnSquares()
        {
            float angleStep = 360f / squareCount;

            for (int i = 0; i < squareCount; i++)
            {

                float currentAngle = i * angleStep * Mathf.Deg2Rad;

                float x = Mathf.Cos(currentAngle) * radius;
                float y = Mathf.Sin(currentAngle) * radius;

                Vector3 spawnPosition = transform.position + new Vector3(x, y, 0);

                GameObject newSquare = Instantiate(square, spawnPosition, Quaternion.identity, transform);
                //newSquare.GetComponent<SquareMove>().vector = new Vector2(x, y).normalized;
                newSquare.transform.up = (transform.position - spawnPosition).normalized;
                squares.Add(newSquare);
            }

            isRotation = true;
        }

        public void DeleteSquares()
        {
            foreach (var obj in squares)
            {
                Destroy(obj);
            }
            squares.Clear();
        }

        public void Proximity()
        {
            isRotation = false;
            foreach (var obj in squares)
            {
                Vector2 toCenter = ((Vector2)transform.position - (Vector2)obj.transform.position).normalized;
                obj.GetComponent<Rigidbody2D>().linearVelocity = toCenter * proximitySpeed;
            }

            isProximity = true;

            Debug.Log("Proximity start");
        }

        private void StopProximity()
        {
            foreach (var obj in squares)
            {
                obj.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(0, 0);
            }
            isProximity = false;
            isRotation = true;

            Debug.Log("Proximity end");
        }
    }
}
