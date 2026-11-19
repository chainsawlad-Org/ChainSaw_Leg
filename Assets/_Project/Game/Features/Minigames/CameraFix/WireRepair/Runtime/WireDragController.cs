using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChainSawLeg.Features.Minigames
{
    public class WireDragController : MonoBehaviour,
        IPointerDownHandler,
        IDragHandler,
        IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform wireLine;
        [SerializeField] private RectTransform target;

        [Header("Settings")]
        [SerializeField] private float targetDetectionPadding = 10f;

        private RectTransform wireRoot;
        private RectTransform parentRect;
        private Canvas canvas;

        private bool isDragging;
        private bool isConnected;

        private float initialRotation;

        private void Awake()
        {
            wireRoot = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();

            if (canvas == null)
            {
                Debug.LogError($"[{name}] Canvas not found!", this);
                enabled = false;
                return;
            }

            parentRect = wireRoot.parent as RectTransform;

            initialRotation = wireRoot.localEulerAngles.z;

            // Линия изначально скрыта.
            wireLine.sizeDelta = new Vector2(0f, wireLine.sizeDelta.y);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isConnected || !enabled)
                return;

            isDragging = true;

            UpdateWire(eventData.position, eventData.pressEventCamera);

            TryConnect(eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || isConnected)
                return;

            UpdateWire(eventData.position, eventData.pressEventCamera);

            TryConnect(eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isDragging || isConnected)
                return;

            isDragging = false;

            ReturnWire();
        }

        private void UpdateWire(Vector2 screenPosition, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentRect,
                    screenPosition,
                    eventCamera,
                    out Vector2 localPointerPosition))
            {
                return;
            }

            // Направление от точки опоры к курсору.
            Vector2 direction = localPointerPosition - (Vector2)wireRoot.localPosition;

            float distance = direction.magnitude;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            // Поворачиваем родительский объект.
            wireRoot.localRotation = Quaternion.Euler(0f, 0f, angle);

            // Удлиняем линию.
            wireLine.sizeDelta = new Vector2(
                distance,
                wireLine.sizeDelta.y
            );
        }

        private void TryConnect(Vector2 screenPosition, Camera eventCamera)
        {
            if (target == null)
                return;

            // Проверяем, находится ли курсор внутри правильной точки.
            if (!RectTransformUtility.RectangleContainsScreenPoint(
                    target,
                    screenPosition,
                    eventCamera))
            {
                return;
            }

            ConnectWire();
        }

        private void ConnectWire()
        {
            // Находим позицию цели относительно Canvas.
            Vector2 targetPosition = parentRect.InverseTransformPoint(target.position);

            // Находим направление от начала провода до цели.
            Vector2 direction = targetPosition - (Vector2)wireRoot.localPosition;

            float distance = direction.magnitude;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            // Фиксируем провод точно на цели.
            wireRoot.localRotation = Quaternion.Euler(0f, 0f, angle);

            wireLine.sizeDelta = new Vector2(
                distance,
                wireLine.sizeDelta.y
            );

            isConnected = true;
            isDragging = false;

            Debug.Log($"{name}: Wire connected!");
        }

        private void ReturnWire()
        {
            wireRoot.localRotation = Quaternion.Euler(0f, 0f, initialRotation);

            wireLine.sizeDelta = new Vector2(
                0f,
                wireLine.sizeDelta.y
            );

            Debug.Log($"{name}: Wire returned.");
        }
    }
}