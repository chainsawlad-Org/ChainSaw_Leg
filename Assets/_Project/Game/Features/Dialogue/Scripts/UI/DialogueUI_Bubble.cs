using TMPro;
using UnityEngine;

namespace ChainSawLeg.UI.Features.Dialogue.Bubble
{
    public sealed class DialogueBubbleView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform bubbleBackground;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private RectTransform bubbleTail;

        [Header("Position")]
        [SerializeField] private Vector3 positionOffset = new Vector3(0f, 2f, 0f);

        private Transform target;

        private void LateUpdate()
        {
            if (target == null)
                return;

            transform.position = target.position + positionOffset;
        }

        public void Show(string text)
        {
            dialogueText.text = text;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            target = null;
            gameObject.SetActive(false);
        }

        public void SetTarget(Transform target)
        {
            this.target = target;
        }

        public void SetPosition(Vector3 worldPosition)
        {
            transform.position = worldPosition;
        }
    }
}