using System;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class WiresMinigameController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WireDragController[] wires;

        private bool isCompleted;

        public event Action OnCompleted;

        private void OnEnable()
        {
            if (wires == null)
                return;

            foreach (WireDragController wire in wires)
            {
                if (wire != null)
                {
                    wire.OnConnected += HandleWireConnected;
                }
            }
        }

        private void OnDisable()
        {
            if (wires == null)
                return;

            foreach (WireDragController wire in wires)
            {
                if (wire != null)
                {
                    wire.OnConnected -= HandleWireConnected;
                }
            }
        }

        private void HandleWireConnected(WireDragController connectedWire)
        {
            if (isCompleted)
                return;

            Debug.Log($"Wires: {connectedWire.name} connected.");

            if (!AreAllWiresConnected())
                return;

            CompleteMinigame();
        }

        private bool AreAllWiresConnected()
        {
            if (wires == null || wires.Length == 0)
                return false;

            foreach (WireDragController wire in wires)
            {
                if (wire == null || !wire.IsConnected)
                    return false;
            }

            return true;
        }

        private void CompleteMinigame()
        {
            if (isCompleted)
                return;

            isCompleted = true;

            Debug.Log("Wires minigame completed!");

            OnCompleted?.Invoke();
        }
    }
}