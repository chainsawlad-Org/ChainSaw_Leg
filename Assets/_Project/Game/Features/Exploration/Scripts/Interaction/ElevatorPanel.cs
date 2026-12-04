
using DG.Tweening;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Features.Exploration
{
    public class ElevatorPanel : MonoBehaviour, IInteractable
    {
        [Header("Elevator")]
        [SerializeField] private ColledgeManager colledgeManager;
        [SerializeField] private GameObject coridorDoor;
        [SerializeField] private GameObject hallDoor;

        private CameraFlow cameraFlow;
        private bool isAvailable = true;

        [Inject]
        public void Construct(CameraFlow cameraFlow)
        {
            this.cameraFlow = cameraFlow;
        }

        private void Start()
        {
            SynchronizeDoors();
        }

        public string GetInteractionPrompt() => "Press [E] to talk";

        public bool CanInteract()
        {
            return isAvailable &&
                   colledgeManager != null &&
                   !colledgeManager.IsTransitioning;
        }

        public void Interact()
        {
            if (!CanInteract())
                return;

            isAvailable = false;

            int nextFloorIndex = colledgeManager.CurrentFloorIndex == 0
                ? 1
                : 0;

            coridorDoor.SetActive(false);
            hallDoor.SetActive(false);

            cameraFlow.AddShakeEffect(0.025f, 20);

            colledgeManager.ChangeFloor(nextFloorIndex);

            DOVirtual.DelayedCall(3f, () =>
            {
                cameraFlow.RemoveShakeEffect();

                isAvailable = true;

                SynchronizeDoors();
            });
        }

        public void SynchronizeDoors()
        {
            bool secondFloorActive = colledgeManager.CurrentFloorIndex == 1;

            coridorDoor.SetActive(!secondFloorActive);
            hallDoor.SetActive(secondFloorActive);
        }
    }
}
