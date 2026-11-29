using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class Sword : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.tag == "Enemy")
            {
                Destroy(collision.gameObject);
            }
        }
    }
}
