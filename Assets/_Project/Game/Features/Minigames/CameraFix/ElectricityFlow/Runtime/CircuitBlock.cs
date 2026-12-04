
using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public enum CircuitBlockType
    {
        Start,
        End,
        Straight,
        Turn,
        Modifier,
        Empty
    }

    public class CircuitBlock : MonoBehaviour
    {
        [Header("Block Settings")]
        [SerializeField] private CircuitBlockType blockType;
        [SerializeField] private int voltage;
        [SerializeField] private bool isFixed;
        [SerializeField] private bool canBeRemoved;

        [Header("Rotation Settings")]
        [SerializeField] private bool checkRotation = true;
        [SerializeField] private List<int> allowedRotations = new List<int>();

        [Header("Electricity")]
        [SerializeField] private GameObject electricityVisual;

        public CircuitBlockType Type => blockType;
        public int Voltage => voltage;
        public bool IsFixed => isFixed;
        public bool CanBeRemoved => canBeRemoved;
        public bool IsEmpty => blockType == CircuitBlockType.Empty;

        public bool IsCorrectlyRotated()
        {
            if (!checkRotation)
                return true;

            if (allowedRotations == null || allowedRotations.Count == 0)
                return false;

            float currentAngle = transform.localEulerAngles.z;

            foreach (int allowedRotation in allowedRotations)
            {
                float normalizedRotation = Mathf.Repeat(allowedRotation, 360f);

                if (Mathf.Abs(
                    Mathf.DeltaAngle(currentAngle, normalizedRotation)) < 1f)
                {
                    return true;
                }
            }

            return false;
        }

        public void SetBlock(
            CircuitBlockType newType,
            int newVoltage,
            bool newIsFixed,
            bool newCanBeRemoved)
        {
            blockType = newType;
            voltage = newVoltage;
            isFixed = newIsFixed;
            canBeRemoved = newCanBeRemoved;
        }

        private void Awake()
        {
            if (electricityVisual == null)
            {
                Transform visualTransform = transform.Find("ElectricityVisual");

                if (visualTransform != null)
                    electricityVisual = visualTransform.gameObject;
            }

            SetElectricityActive(false);

            if (electricityVisual == null)
            {
                Debug.LogWarning(
                    $"[CircuitBlock] У блока {name} отсутствует ElectricityVisual.",
                    this);
            }
        }

        public void SetElectricityActive(bool active)
        {
            if (electricityVisual != null)
                electricityVisual.SetActive(active);
        }
    }
}
