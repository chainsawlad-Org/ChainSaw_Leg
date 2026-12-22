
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

        [Header("Bubble Size")]
        [SerializeField]
        private Vector2 minBubbleSize =
            new Vector2(16f, 10f);

        [SerializeField]
        private Vector2 maxBubbleSize =
            new Vector2(66f, 24f);

        [SerializeField] private float horizontalPadding = 3f;
        [SerializeField] private float verticalPadding = 2f;

        [Header("Typewriter")]
        [SerializeField] private float charactersPerSecond = 40f;

        private Transform target;
        private RectTransform canvasRect;

        private Coroutine typingCoroutine;

        private readonly List<string> pages = new List<string>();

        private int currentPageIndex;

        public bool IsTyping { get; private set; }

        public bool HasNextPage =>
            currentPageIndex < pages.Count - 1;

        private void Awake()
        {
            canvasRect = bubbleBackground.parent as RectTransform;
        }

        private void LateUpdate()
        {
            if (target == null || bubbleTail == null)
                return;

            Vector3 targetPosition =
                target.position + positionOffset;

            Vector3 offset =
                targetPosition - bubbleTail.position;

            transform.position += offset;
        }

        public void Show(string text)
        {
            gameObject.SetActive(true);

            StopTyping();

            pages.Clear();

            SetMaximumLayout();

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

        private void SetMaximumLayout()
        {
            if (canvasRect == null)
                return;

            ApplyBubbleSize(maxBubbleSize);
        }

        private void ResizeBubbleForText()
        {
            if (canvasRect == null)
                return;

            float maxTextWidth =
                maxBubbleSize.x - horizontalPadding * 2f;

            float maxTextHeight =
                maxBubbleSize.y - verticalPadding * 2f;

            Vector2 unconstrainedSize =
                dialogueText.GetPreferredValues(
                    Mathf.Infinity,
                    Mathf.Infinity);

            float textWidth = Mathf.Clamp(
                unconstrainedSize.x,
                minBubbleSize.x - horizontalPadding * 2f,
                maxTextWidth);

            Vector2 preferredSize =
                dialogueText.GetPreferredValues(
                    textWidth,
                    Mathf.Infinity);

            float textHeight = Mathf.Clamp(
                preferredSize.y,
                0f,
                maxTextHeight);

            float bubbleWidth = Mathf.Clamp(
                textWidth + horizontalPadding * 2f,
                minBubbleSize.x,
                maxBubbleSize.x);

            float bubbleHeight = Mathf.Clamp(
                textHeight + verticalPadding * 2f,
                minBubbleSize.y,
                maxBubbleSize.y);

            ApplyBubbleSize(
                new Vector2(bubbleWidth, bubbleHeight));

            Debug.Log(
                $"[Bubble] Text: {dialogueText.text}\n" +
                $"Preferred: {preferredSize}\n" +
                $"Lines: {dialogueText.textInfo.lineCount}\n" +
                $"Canvas: {canvasRect.rect.size}\n" +
                $"Background: {bubbleBackground.rect.size}\n" +
                $"Text Rect: {dialogueText.rectTransform.rect.size}");
        }

        private void ApplyBubbleSize(Vector2 size)
        {
            canvasRect.sizeDelta = size;

            bubbleBackground.anchorMin = Vector2.zero;
            bubbleBackground.anchorMax = Vector2.one;
            bubbleBackground.offsetMin = Vector2.zero;
            bubbleBackground.offsetMax = Vector2.zero;

            RectTransform textRect = dialogueText.rectTransform;

            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);

            textRect.sizeDelta = new Vector2(
                size.x - horizontalPadding * 2f,
                size.y - verticalPadding * 2f);

            textRect.anchoredPosition = Vector2.zero;

            Canvas.ForceUpdateCanvases();
            dialogueText.ForceMeshUpdate();
        }

        private void ShowPage()
        {
            if (pages.Count == 0)
                return;

            StopTyping();

            string pageText = pages[currentPageIndex];

            dialogueText.text = pageText;
            dialogueText.maxVisibleCharacters = int.MaxValue;

            dialogueText.ForceMeshUpdate();

            ResizeBubbleForText();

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
