using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class TriggerSquaer : MonoBehaviour
    {
        [SerializeField] private Transform squaerSpawn;
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.tag == "Player")
            {
                for (int i = 0; i < squaerSpawn.childCount; i++)
                {
                    SquareSpawn spawn = squaerSpawn.GetChild(i).GetComponent<SquareSpawn>();
                    spawn.isActive = true;
                }

                gameObject.SetActive(false);
            }
        }
    }
}
