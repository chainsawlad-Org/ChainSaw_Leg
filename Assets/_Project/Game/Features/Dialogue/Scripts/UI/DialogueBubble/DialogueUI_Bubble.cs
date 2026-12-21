using System.Collections;
using TMPro;
using UnityEngine;

namespace ChainSawLeg.UI.Features.Dialogue
{
    public sealed class DialogueUI_Bubble : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform bubbleBackground;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private RectTransform bubbleTail;

        [Header("Position")]
        [SerializeField] private Vector3 positionOffset = new Vector3(0f, 2f, 0f);

        [Header("Typewriter")]
        [SerializeField] private float charactersPerSecond = 40f;

        private Transform target;
        private Coroutine typingCoroutine;

        private Vector3 tailInitialPosition;

        public bool IsTyping { get; private set; }

        private void Awake()
        {
            if (bubbleTail != null)
                tailInitialPosition = bubbleTail.localPosition;
        }

        private void LateUpdate()
        {
            if (target == null || bubbleTail == null)
                return;

            Vector3 offset = target.position - bubbleTail.position;

            transform.position += offset;
        }

        public void Show(string text)
        {
            gameObject.SetActive(true);

            StopTyping();

            dialogueText.text = text;
            dialogueText.maxVisibleCharacters = 0;

            typingCoroutine = StartCoroutine(TypeText());
        }

        public void CompleteTyping()
        {
            if (!IsTyping)
                return;

            StopTyping();

            dialogueText.maxVisibleCharacters = dialogueText.textInfo.characterCount;
        }

        public void Hide()
        {
            StopTyping();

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

        private IEnumerator TypeText()
        {
            dialogueText.ForceMeshUpdate();

            int characterCount = dialogueText.textInfo.characterCount;

            if (characterCount == 0)
            {
                IsTyping = false;
                typingCoroutine = null;
                yield break;
            }

            IsTyping = true;
            dialogueText.maxVisibleCharacters = 0;

            float delay = 1f / Mathf.Max(1f, charactersPerSecond);

            for (int i = 1; i <= characterCount; i++)
            {
                dialogueText.maxVisibleCharacters = i;

                yield return new WaitForSeconds(delay);
            }

            IsTyping = false;
            typingCoroutine = null;
        }

        private void StopTyping()
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            IsTyping = false;
        }
    }
}