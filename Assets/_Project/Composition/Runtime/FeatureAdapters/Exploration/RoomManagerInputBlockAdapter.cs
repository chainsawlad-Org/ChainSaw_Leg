using ChainSawLeg.Features.Exploration;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Composition
{
    public sealed class RoomManagerInputBlockAdapter : MonoBehaviour
    {
        [SerializeField] private RoomManager roomManager;

        [Inject]
        public void Construct(
            IGameplayInputBlockService inputBlockService,
            CameraFlow cameraFlow)
        {
            if (roomManager == null)
            {
                Debug.LogError(
                    "[RoomManagerInputBlockAdapter] RoomManager is not assigned.",
                    this);
                enabled = false;
                return;
            }

            roomManager.ConfigureInputBlocking(
                inputBlockService,
                cameraFlow);
        }
    }
}