using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class SquareFollow : MonoBehaviour
    {
        [SerializeField] private GameObject curosr;
        [SerializeField] private float speed;
        [SerializeField] private Rigidbody2D rb;

        void Start()
        {
            curosr = GameObject.FindGameObjectWithTag("Player");
        }
        void Update()
        {
            Rotation();
            Move();
        }

        private void Move()
        {
            rb.linearVelocity = -speed * (transform.position - curosr.transform.position).normalized;
        }

        private void Rotation()
        {
            gameObject.transform.up = transform.position - curosr.transform.position;
        }
    }
}
