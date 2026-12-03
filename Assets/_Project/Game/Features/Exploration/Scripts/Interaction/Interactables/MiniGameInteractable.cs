
using UnityEngine;
using UnityEngine.Events;

namespace ChainSawLeg.Features.Exploration
{
    public sealed class MiniGameInteractable : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] private string interactionPrompt = "Press E to interact";
        [SerializeField] private UnityEvent onInteract;

        public string GetInteractionPrompt()
        {
            return interactionPrompt;
        }

        public bool CanInteract()
        {
            return true;
        }

        public void Interact()
        {
            if (!CanInteract())
                return;

            onInteract?.Invoke();
        }

        private void OnValidate()
        {
            interactionPrompt = string.IsNullOrWhiteSpace(interactionPrompt)
                ? "Press E to interact"
                : interactionPrompt.Trim();
        }
    }
}
