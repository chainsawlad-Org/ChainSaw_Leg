
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public sealed class DialogueUI_Bubble : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform bubbleBackground;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private RectTransform bubbleTail;

        [Header("Position")]
        [SerializeField]
        private Vector3 positionOffset =
            new Vector3(0f, 2f, 0f);

        [Header("Typewriter")]
        [SerializeField] private float charactersPerSecond = 40f;

        private Transform target;
        private Coroutine typingCoroutine;

        private readonly List<string> pages = new List<string>();

        private int currentPageIndex;

        public bool IsTyping { get; private set; }

        public bool HasNextPage =>
            currentPageIndex < pages.Count - 1;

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

            pages.Clear();

            pages.AddRange(
                BubbleDialogueTextPaginator.CreatePages(
                    dialogueText,
                    text));

            currentPageIndex = 0;

            ShowPage();
        }

        public void ShowNextPage()
        {
            if (!HasNextPage || IsTyping)
                return;

            currentPageIndex++;

            ShowPage();
        }

        public void CompleteTyping()
        {
            if (!IsTyping)
                return;

            StopTyping();

            dialogueText.ForceMeshUpdate();

            dialogueText.maxVisibleCharacters =
                dialogueText.textInfo.characterCount;
        }

        public void Hide()
        {
            StopTyping();

            pages.Clear();
            currentPageIndex = 0;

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

        private void ShowPage()
        {
            if (pages.Count == 0)
                return;

            StopTyping();

            dialogueText.text = pages[currentPageIndex];

            dialogueText.maxVisibleCharacters = 0;

            dialogueText.ForceMeshUpdate();

            typingCoroutine = StartCoroutine(TypeText());
        }

        private IEnumerator TypeText()
        {
            dialogueText.ForceMeshUpdate();

            int characterCount =
                dialogueText.textInfo.characterCount;

            if (characterCount == 0)
            {
                IsTyping = false;
                typingCoroutine = null;
                yield break;
            }

            IsTyping = true;

            dialogueText.maxVisibleCharacters = 0;

            float delay =
                1f / Mathf.Max(1f, charactersPerSecond);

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
