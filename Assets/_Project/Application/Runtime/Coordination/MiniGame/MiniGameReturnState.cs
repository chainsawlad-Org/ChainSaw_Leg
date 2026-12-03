
namespace ChainSawLeg.Application
{
    public struct MiniGameReturnState
    {
        public float PositionX { get; }
        public float PositionY { get; }

        public int FloorIndex { get; }
        public int RoomIndex { get; }

        public MiniGameReturnState(
            float positionX,
            float positionY,
            int floorIndex,
            int roomIndex)
        {
            PositionX = positionX;
            PositionY = positionY;
            FloorIndex = floorIndex;
            RoomIndex = roomIndex;
        }
    }
}
