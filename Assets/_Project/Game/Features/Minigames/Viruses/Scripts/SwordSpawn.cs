using Codice.CM.Common;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class SwordSpawn : MonoBehaviour
    {
        [SerializeField] private float radius;
        [SerializeField] private float speedRotation;
        [SerializeField] private GameObject sword;
        [SerializeField] private GameObject currentSword;

        public void Sapwn()
        {
            Vector2 spawnPosition = (Vector2)gameObject.transform.position + new Vector2 (0f, radius);
            currentSword = Instantiate(sword, spawnPosition, Quaternion.identity, gameObject.transform);
        }

        public void SwordDelete()
        {
            if (currentSword != null)
            {
                Destroy(currentSword);
            }
        }

        private void Update()
        {
            transform.Rotate(0f, 0f, speedRotation * Time.deltaTime);
        }
    }
}
