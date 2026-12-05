using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class TriggerSquarå : MonoBehaviour
    {
        [SerializeField] private Transform squareSpawn;
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.tag == "Player")
            {
                SquareSpawn[] spawners = squareSpawn.GetComponentsInChildren<SquareSpawn>();
                foreach (SquareSpawn spawn in spawners)
                {
                    spawn.isActive = true;
                }

                gameObject.SetActive(false);
            }
        }
    }
}
