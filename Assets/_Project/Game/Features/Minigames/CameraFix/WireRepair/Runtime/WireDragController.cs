using System;
using UnityEngine;
using UnityEngine.EventSystems;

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

        public event Action<WireDragController> OnConnected;

        public bool IsConnected => isConnected;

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

            Vector2 direction = localPointerPosition - (Vector2)wireRoot.localPosition;

            float distance = direction.magnitude;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            wireRoot.localRotation = Quaternion.Euler(0f, 0f, angle);

            wireLine.sizeDelta = new Vector2(
                distance,
                wireLine.sizeDelta.y
            );
        }

        private void TryConnect(Vector2 screenPosition, Camera eventCamera)
        {
            if (target == null)
                return;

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
            Vector2 targetPosition = parentRect.InverseTransformPoint(target.position);

            Vector2 direction = targetPosition - (Vector2)wireRoot.localPosition;

            float distance = direction.magnitude;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            wireRoot.localRotation = Quaternion.Euler(0f, 0f, angle);

            wireLine.sizeDelta = new Vector2(
                distance,
                wireLine.sizeDelta.y
            );

            isConnected = true;
            isDragging = false;

            Debug.Log($"{name}: Wire connected!");

            OnConnected?.Invoke(this);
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
