using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class BonusSword : MonoBehaviour
    {
        [SerializeField] private SwordSpawn swordSpawn;
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.tag == "Player")
            {
                swordSpawn.Sapwn();
                gameObject.SetActive(false);
            }
        }
    }
}
