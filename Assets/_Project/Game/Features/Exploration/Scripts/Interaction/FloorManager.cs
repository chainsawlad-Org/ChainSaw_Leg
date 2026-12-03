
using System;
using UnityEngine;

namespace ChainSawLeg.Features.Exploration
{
    public class FloorManager : MonoBehaviour
    {
        [SerializeField] private RoomManager[] rooms;

        public int GetActiveRoomIndex()
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                if (rooms[i] != null && rooms[i].IsOpen)
                    return i;
            }

            return -1;
        }

        public void RestoreRoomState(int roomIndex)
        {
            if (roomIndex < 0 || roomIndex >= rooms.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(roomIndex),
                    roomIndex,
                    $"Invalid room index on floor '{name}'.");
            }

            for (int i = 0; i < rooms.Length; i++)
            {
                if (rooms[i] == null)
                {
                    Debug.LogError(
                        $"Room at index {i} is not assigned on floor '{name}'.",
                        this);
                    continue;
                }

                rooms[i].SetRoomStateImmediately(i == roomIndex);
            }
        }

        public void SetFloorState(bool state, float duration)
        {
            foreach (RoomManager room in rooms)
            {
                if (room != null)
                    room.ChangeLevel(state, duration);
            }
        }
    }
}
