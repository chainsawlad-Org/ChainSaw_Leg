
using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace ChainSawLeg.Features.Exploration
{
    public class RoomManager : MonoBehaviour
    {
        [Header("Room Settings")]
        [SerializeField] private SortingGroup sortingGroup;
        [SerializeField] private Color onCloseColor = new Color(0.2f, 0.2f, 0.2f, 1f);
        [SerializeField] private Transform leftUpperBound;
        [SerializeField] private Transform rightLowerBound;
        [SerializeField] private bool isStartRoom;

        [Header("Events")]
        [SerializeField] private UnityEvent onOpen;
        [SerializeField] private UnityEvent onClose;

        private IGameplayInputBlockService gameplayInputBlockService;
        private CameraFlow cameraFlow;

        private readonly Dictionary<SpriteRenderer, Color> baseSpriteColors = new();
        private readonly List<Tween> colorTweens = new();

        private SpriteRenderer[] roomSprites;
        private int initialSortingOrder;
        private bool visualsInitialized;

        public Bounds roomBounds { get; private set; }
        public readonly float transitionDuration = 1f;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (visualsInitialized)
                return;

            if (sortingGroup == null)
            {
                throw new InvalidOperationException(
                    $"SortingGroup is not assigned on RoomManager '{name}'.");
            }

            roomSprites = GetComponentsInChildren<SpriteRenderer>(true);
            initialSortingOrder = sortingGroup.sortingOrder;

            baseSpriteColors.Clear();

            foreach (SpriteRenderer sprite in roomSprites)
            {
                if (sprite != null)
                    baseSpriteColors.Add(sprite, sprite.color);
            }

            visualsInitialized = true;
        }

        public void ConfigureInputBlocking(
            IGameplayInputBlockService inputBlockService,
            CameraFlow cameraFlow)
        {
            EnsureInitialized();

            gameplayInputBlockService = inputBlockService
                ?? throw new ArgumentNullException(nameof(inputBlockService));

            this.cameraFlow = cameraFlow
                ?? throw new ArgumentNullException(nameof(cameraFlow));

            if (leftUpperBound == null || rightLowerBound == null)
            {
                throw new InvalidOperationException(
                    $"Room bounds are not assigned on RoomManager '{name}'.");
            }

            roomBounds = CreateBoundsFromTransforms(
                leftUpperBound.position,
                rightLowerBound.position);
        }

        private void Start()
        {
            EnsureInitialized();
            InitializeRoomState();
        }

        public void ChangeLevel(bool state, float duration)
        {
            EnsureInitialized();

            foreach (SpriteRenderer sprite in roomSprites)
            {
                if (sprite == null)
                    continue;

                Color targetColor = sprite.color;

                if (state)
                {
                    targetColor = onCloseColor;
                }
                else
                {
                    targetColor.a = 0f;
                }

                AnimateColor(sprite, targetColor, duration);
            }
        }

        public void OpenRoom()
        {
            EnsureInitialized();

            IsOpen = true;

            SetActiveColliders(true);

            foreach (SpriteRenderer sprite in roomSprites)
            {
                if (sprite == null ||
                    !baseSpriteColors.TryGetValue(sprite, out Color baseColor))
                    continue;

                AnimateColor(
                    sprite,
                    baseColor,
                    transitionDuration * 0.5f);
            }

            sortingGroup.sortingOrder = initialSortingOrder;
            sortingGroup.enabled = false;

            cameraFlow.bounds = roomBounds;

            DOVirtual.DelayedCall(
                transitionDuration * 0.5f,
                () => gameplayInputBlockService.ReleaseBlock(
                    InputBlockChannels.Gameplay));

            onOpen?.Invoke();
        }

        public void CloseRoom(
            RoomManager nextRoom,
            Action onClose,
            Vector2 nextPlayerPosition)
        {
            EnsureInitialized();

            IsOpen = false;

            cameraFlow.TransitToRoom(
                nextRoom.roomBounds,
                transitionDuration,
                nextPlayerPosition);

            gameplayInputBlockService.AcquireBlock(
                InputBlockChannels.Gameplay);

            foreach (SpriteRenderer sprite in roomSprites)
            {
                if (sprite == null ||
                    !baseSpriteColors.TryGetValue(sprite, out Color baseColor))
                    continue;

                AnimateColor(
                    sprite,
                    onCloseColor,
                    transitionDuration);
            }

            DOVirtual.DelayedCall(transitionDuration * 0.5f, () =>
            {
                sortingGroup.sortingOrder = initialSortingOrder - 1;

                SetActiveColliders(false);
                sortingGroup.enabled = true;

                onClose?.Invoke();
                this.onClose?.Invoke();
            });
        }

        public void SetRoomStateImmediately(bool isOpen)
        {
            EnsureInitialized();
            StopColorTweens();

            IsOpen = isOpen;

            SetActiveColliders(isOpen);

            foreach (SpriteRenderer sprite in roomSprites)
            {
                if (sprite == null ||
                    !baseSpriteColors.TryGetValue(sprite, out Color baseColor))
                    continue;

                sprite.color = isOpen ? baseColor : onCloseColor;
            }

            sortingGroup.sortingOrder = isOpen
                ? initialSortingOrder
                : initialSortingOrder - 1;

            sortingGroup.enabled = !isOpen;

            if (isOpen && cameraFlow != null)
                cameraFlow.bounds = roomBounds;
        }

        private void AnimateColor(
            SpriteRenderer sprite,
            Color targetColor,
            float duration)
        {
            Tween tween = DOVirtual.Color(
                sprite.color,
                targetColor,
                duration,
                color => sprite.color = color);

            colorTweens.Add(tween);
        }

        private void StopColorTweens()
        {
            foreach (Tween tween in colorTweens)
            {
                if (tween != null && tween.IsActive())
                    tween.Kill();
            }

            colorTweens.Clear();
        }

        private void SetActiveColliders(bool active)
        {
            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>(true))
                collider.enabled = active;
        }

        private Bounds CreateBoundsFromTransforms(
            Vector3 leftUpperBound,
            Vector3 rightLowerBound)
        {
            Vector3 center = (leftUpperBound + rightLowerBound) * 0.5f;

            Vector3 size = new Vector3(
                Mathf.Abs(rightLowerBound.x - leftUpperBound.x),
                Mathf.Abs(leftUpperBound.y - rightLowerBound.y),
                Mathf.Abs(rightLowerBound.z - leftUpperBound.z));

            return new Bounds(center, size);
        }

        private void InitializeRoomState()
        {
            IsOpen = isStartRoom;

            SetActiveColliders(isStartRoom);

            sortingGroup.sortingOrder = isStartRoom
                ? initialSortingOrder
                : initialSortingOrder - 1;

            sortingGroup.enabled = !isStartRoom;

            if (isStartRoom && cameraFlow != null)
                cameraFlow.bounds = roomBounds;
        }
    }
}
