
using DG.Tweening;
using UnityEngine;

namespace ChainSawLeg.Features.Exploration
{
    public class ColledgeManager : MonoBehaviour
    {
        [Header("Floors")]
        [SerializeField] private FloorManager firstFloorManager;
        [SerializeField] private FloorManager secondFloorManager;

        [Header("Transition")]
        [SerializeField] private float floorTransitionDuration = 1f;
        [SerializeField] private float floorSwitchDelay = 2f;

        public int CurrentFloorIndex { get; private set; }

        public bool IsTransitioning { get; private set; }

        private Tween transitionTween;

        private FloorManager CurrentFloor =>
            GetFloor(CurrentFloorIndex);

        private FloorManager GetFloor(int index)
        {
            return index switch
            {
                0 => firstFloorManager,
                1 => secondFloorManager,
                _ => null
            };
        }

        private void Start()
        {
            InitializeDefaultFloor();
        }

        private void InitializeDefaultFloor()
        {
            CurrentFloorIndex = 0;
            IsTransitioning = false;

            firstFloorManager.gameObject.SetActive(true);
            secondFloorManager.gameObject.SetActive(false);
        }

        public int GetActiveRoomIndex()
        {
            return CurrentFloor.GetActiveRoomIndex();
        }

        public void ChangeFloor(int index)
        {
            if (IsTransitioning)
                return;

            if (index < 0 || index > 1)
                return;

            if (index == CurrentFloorIndex)
                return;

            IsTransitioning = true;

            FloorManager previousFloor = CurrentFloor;
            FloorManager nextFloor = GetFloor(index);

            previousFloor.SetFloorState(false, floorTransitionDuration);

            transitionTween = DOVirtual.DelayedCall(
                floorSwitchDelay,
                () =>
                {
                    previousFloor.gameObject.SetActive(false);

                    nextFloor.gameObject.SetActive(true);

                    nextFloor.SetFloorState(true, floorTransitionDuration);

                    CurrentFloorIndex = index;
                    IsTransitioning = false;
                    transitionTween = null;
                });
        }

        public void RestoreFloorImmediately(int index)
        {
            if (index < 0 || index > 1)
            {
                Debug.LogError($"Invalid floor index: {index}", this);
                return;
            }

            StopTransition();

            CurrentFloorIndex = index;
            IsTransitioning = false;

            bool firstFloorActive = index == 0;

            firstFloorManager.gameObject.SetActive(firstFloorActive);
            secondFloorManager.gameObject.SetActive(!firstFloorActive);

            firstFloorManager.SetFloorState(firstFloorActive, 0f);
            secondFloorManager.SetFloorState(!firstFloorActive, 0f);
        }

        public void RestoreStateImmediately(int floorIndex, int roomIndex)
        {
            RestoreFloorImmediately(floorIndex);

            FloorManager floor = GetFloor(floorIndex);

            if (floor == null)
                return;

            floor.RestoreRoomState(roomIndex);
        }

        private void StopTransition()
        {
            if (transitionTween != null && transitionTween.IsActive())
                transitionTween.Kill();

            transitionTween = null;
        }

        private void OnDestroy()
        {
            StopTransition();
        }
    }
}
