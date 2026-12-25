using UnityEngine;

namespace MetroPolice.Traffic
{
    public enum RoadTurnDirection
    {
        Straight,
        Left,
        Right,
        UTurn
    }

    /// <summary>
    /// Runtime lane metadata attached to a generated traffic waypoint.
    /// Two-way roads use index 0 for the inner/left lane and index 1 for
    /// the outer/right lane. One-way roads use index 0 for the rightmost lane,
    /// with higher indices progressively farther left.
    /// </summary>
    public sealed class RoadLaneWaypointData : MonoBehaviour
    {
        public float RoadWidth { get; private set; }
        public int LaneCount { get; private set; }
        public int LaneIndex { get; private set; }
        public float LaneWidth { get; private set; }
        public bool OneWay { get; private set; }
        public bool IsIntersection { get; private set; }
        public bool IsMerge { get; private set; }
        public RoadTurnDirection TurnDirection { get; private set; }
        public int NodeIndex { get; private set; } = -1;
        public bool IsValid { get; private set; }

        public void Configure(float roadWidth, int laneCount, int laneIndex, bool oneWay,
            bool isIntersection = false, bool isMerge = false,
            RoadTurnDirection turnDirection = RoadTurnDirection.Straight,
            int nodeIndex = -1)
        {
            RoadWidth = Mathf.Max(4f, roadWidth);
            LaneCount = Mathf.Clamp(laneCount, 1, 4);
            LaneIndex = Mathf.Clamp(laneIndex, 0, LaneCount - 1);
            OneWay = oneWay;
            IsIntersection = isIntersection;
            IsMerge = isMerge;
            TurnDirection = turnDirection;
            NodeIndex = nodeIndex;
            LaneWidth = OneWay ? RoadWidth / LaneCount : RoadWidth / (LaneCount * 2f);
            IsValid = true;
        }

        public float GetLaneOffset(int laneIndex)
        {
            int safeIndex = Mathf.Clamp(laneIndex, 0, LaneCount - 1);
            if (OneWay)
            {
                if (LaneCount == 1) return 0f;
                return ((LaneCount - 1) * 0.5f - safeIndex) * LaneWidth;
            }
            return (safeIndex + 0.5f) * LaneWidth;
        }

        public bool TryGetAdjacentLane(out int adjacentLane)
        {
            adjacentLane = LaneIndex;
            if (!IsValid || LaneCount < 2) return false;
            if (OneWay)
                adjacentLane = LaneIndex == 0 ? 1 : LaneIndex - 1;
            else
            {
                // On a two-way road, only move from the outer/right lane
                // into the inner/left passing lane. Never pass on the shoulder.
                if (LaneIndex != 1) return false;
                adjacentLane = 0;
            }
            return true;
        }

        public void SetLaneIndex(int laneIndex)
        {
            LaneIndex = Mathf.Clamp(laneIndex, 0, LaneCount - 1);
        }
    }
}
