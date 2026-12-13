using System.Collections;
using TMPro;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

namespace ChainSawLeg.Features.Minigames
{
    public class CameraTrigger : MonoBehaviour
    {
        [SerializeField] private Transform nextPoint;
        [SerializeField] private Transform camera;

        [SerializeField] private float duration;

        private Coroutine camMovoment;
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if ( collision.gameObject.tag == "Player" && camera.transform.position != nextPoint.transform.position)
            {
                if (camMovoment != null) StopCoroutine(camMovoment);
                camMovoment = StartCoroutine(ÑameraMovement());
            }
        }

        public void StopCameraMovement()
        {
            if (camMovoment != null) StopCoroutine(camMovoment);
            camMovoment = null;
        }

        IEnumerator ÑameraMovement()
        {
            Vector3 startPosition = camera.transform.position;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                camera.transform.position = Vector3.Lerp(startPosition, nextPoint.transform.position, smoothT);

                yield return null;
            }

            camera.transform.position = nextPoint.transform.position;
        }
    }
}
