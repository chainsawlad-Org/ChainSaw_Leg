using System;
using UnityEngine;

namespace ChainSawLeg.Features.Exploration
{
    public class ElevatorMirror : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer cloneSprite;
        [SerializeField] private SpriteRenderer playerSprite;
        [SerializeField] private Transform mirrorPoint;
        [SerializeField] private float offsetX;

        private void Update()
        {
            if (Mathf.Abs(mirrorPoint.transform.position.x - playerSprite.transform.position.x) > 15) return;
            cloneSprite.flipX = playerSprite.flipX;

            float x = playerSprite.transform.position.x + offsetX;
            float y = 2 * mirrorPoint.position.y - playerSprite.transform.position.y;
            
            cloneSprite.transform.position = new Vector2(x, y);
        }
    }
}
