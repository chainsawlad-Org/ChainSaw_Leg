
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

        public CircuitBlockType Type => blockType;
        public int Voltage => voltage;
        public bool IsFixed => isFixed;
        public bool CanBeRemoved => canBeRemoved;
        public bool IsEmpty => blockType == CircuitBlockType.Empty;

        public bool IsCorrectlyRotated()
        {
            // Если проверка поворота отключена,
            // считаем любой угол правильным.
            if (!checkRotation)
                return true;

            // Если список пустой, правильных углов нет.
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
    }
}
