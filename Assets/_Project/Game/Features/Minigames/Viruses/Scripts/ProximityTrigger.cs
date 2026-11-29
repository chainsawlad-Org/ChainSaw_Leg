using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class ProximityTrigger : MonoBehaviour
    {
        [SerializeField] private RotationSquare rotationSquare;
        [SerializeField] public bool isActive;
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.tag == "Player")
            {
                if (!isActive)
                {
                    rotationSquare.Proximity();
                    isActive = true;
                }
            }
        }
    }
}
