using DG.Tweening;
using UnityEngine;

namespace ChainSawLeg.Features.Exploration
{
    public class ElevatorBucket : MonoBehaviour, IKickable
    {
        [SerializeField] private ParticleSystem particle;
        [SerializeField] private GameObject normalBucket;
        [SerializeField] private GameObject kickedBucket;
        [SerializeField] private SpriteRenderer elevatorSpriteRenderer;
        [SerializeField] private Sprite dirtyElevatorSprite;
        [SerializeField] private SpriteRenderer mirrorSpriteRenderer;
        [SerializeField] private Sprite dirtyMirrorSprite;

        public void Kick(Vector2 force)
        {
            particle.Play();

            DOVirtual.DelayedCall(0.15f, () =>
            {
                normalBucket.SetActive(false);
                kickedBucket.SetActive(true);
                elevatorSpriteRenderer.sprite = dirtyElevatorSprite;
                mirrorSpriteRenderer.sprite = dirtyMirrorSprite;
            });
        }
    }
}
