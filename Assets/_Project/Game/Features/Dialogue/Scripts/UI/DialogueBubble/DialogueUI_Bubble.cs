using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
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
        [SerializeField] private CanvasGroup canvasGroup;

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

        [Header("Appearance Animation")]
        [SerializeField] private float showDuration = 0.2f;
        [SerializeField] private float showStartScale = 0.7f;

        [Header("Disappearance Animation")]
        [SerializeField] private float hideDuration = 0.15f;
        [SerializeField] private float hideEndScale = 0.7f;

        [Header("Background Dimming")]
        [SerializeField, Range(0f, 1f)]
        private float dimmedAlpha = 0.45f;

        private Transform target;
        private RectTransform canvasRect;

        private Vector3 defaultCanvasScale;

        private Coroutine typingCoroutine;

        private Tween visibilityTween;
        private Tween alphaTween;

        private readonly List<string> pages = new List<string>();

        private int currentPageIndex;

        private bool isHiding;
        private bool hasAppeared;
        private bool isDimmed;

        public bool IsTyping { get; private set; }

        public bool HasNextPage =>
            currentPageIndex < pages.Count - 1;

        private void Awake()
        {
            if (bubbleBackground == null || dialogueText == null)
            {
                Debug.LogError(
                    "[DialogueUI_Bubble] Required references are missing.",
                    this);

                enabled = false;
                return;
            }

            canvasRect = bubbleBackground.parent as RectTransform;

            if (canvasRect == null)
            {
                Debug.LogError(
                    "[DialogueUI_Bubble] Canvas RectTransform was not found.",
                    this);

                enabled = false;
                return;
            }

            if (canvasGroup == null)
                canvasGroup = canvasRect.GetComponent<CanvasGroup>();

            if (canvasGroup == null)
            {
                Debug.LogError(
                    "[DialogueUI_Bubble] CanvasGroup was not found on Canvas.",
                    this);
            }

            defaultCanvasScale = canvasRect.localScale;

            if (canvasGroup != null)
                canvasGroup.alpha = 0f;

            canvasRect.localScale =
                defaultCanvasScale * showStartScale;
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
            if (!enabled)
                return;

            bool shouldAnimate =
                !hasAppeared || isHiding;

            StopVisibilityAnimation();

            gameObject.SetActive(true);

            isHiding = false;

            StopTyping();

            pages.Clear();

            SetMaximumLayout();

            pages.AddRange(
                BubbleDialogueTextPaginator.CreatePages(
                    dialogueText,
                    text));

            currentPageIndex = 0;

            ShowPage(shouldAnimate);
        }

        public void ShowNextPage()
        {
            if (!HasNextPage || IsTyping || isHiding)
                return;

            currentPageIndex++;

            ShowPage(false);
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
            if (!gameObject.activeSelf || isHiding)
                return;

            isHiding = true;

            StopTyping();
            StopVisibilityAnimation();
            StopAlphaAnimation();

            pages.Clear();
            currentPageIndex = 0;

            target = null;

            Sequence sequence = DOTween.Sequence();

            sequence.Join(
                canvasRect.DOScale(
                    defaultCanvasScale * hideEndScale,
                    hideDuration)
                .SetEase(Ease.InBack));

            if (canvasGroup != null)
            {
                alphaTween = canvasGroup
                    .DOFade(0f, hideDuration)
                    .SetEase(Ease.InQuad)
                    .OnComplete(() => alphaTween = null);
            }

            visibilityTween = sequence.OnComplete(() =>
            {
                visibilityTween = null;

                hasAppeared = false;
                isHiding = false;

                gameObject.SetActive(false);
            });
        }

        public void SetTarget(Transform target)
        {
            this.target = target;
        }

        public void SetPosition(Vector3 worldPosition)
        {
            transform.position = worldPosition;
        }

        public void SetDimmed(bool dimmed)
        {
            isDimmed = dimmed;

            if (canvasGroup == null || isHiding)
                return;

            StopAlphaAnimation();

            float targetAlpha =
                isDimmed ? dimmedAlpha : 1f;

            alphaTween = canvasGroup
                .DOFade(targetAlpha, 0.2f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() => alphaTween = null);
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

        private void ShowPage(bool animateAppearance)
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

            if (animateAppearance)
                PlayShowAnimation();

            typingCoroutine = StartCoroutine(TypeText());
        }

        private void PlayShowAnimation()
        {
            hasAppeared = true;

            canvasRect.localScale =
                defaultCanvasScale * showStartScale;

            Sequence sequence = DOTween.Sequence();

            sequence.Join(
                canvasRect.DOScale(
                    defaultCanvasScale,
                    showDuration)
                .SetEase(Ease.OutBack));

            if (canvasGroup != null)
            {
                StopAlphaAnimation();

                float targetAlpha =
                    isDimmed ? dimmedAlpha : 1f;

                alphaTween = canvasGroup
                    .DOFade(targetAlpha, showDuration)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() => alphaTween = null);
            }

            visibilityTween = sequence.OnComplete(() =>
            {
                visibilityTween = null;
            });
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

        private void StopVisibilityAnimation()
        {
            if (visibilityTween == null)
                return;

            visibilityTween.Kill();
            visibilityTween = null;
        }

        private void StopAlphaAnimation()
        {
            if (alphaTween == null)
                return;

            alphaTween.Kill();
            alphaTween = null;
        }

        private void OnDestroy()
        {
            StopTyping();
            StopVisibilityAnimation();
            StopAlphaAnimation();
        }
    }
}