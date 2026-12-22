using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Authoring measurements for orientation and clearance checks, not thousands of per-seat behaviours.</summary>
    public sealed class VenueSeatingSection : MonoBehaviour
    {
        public int tier,rows,seatsPerRow;
        public float rowRun=.86f,rowRise=.48f,seatSpacing=.64f;
        public Transform fullSeatVisual,coarseSeatVisual;
        // Optional variable-width rows support mitered championship corner modules.
        public int[] rowSeatCounts;
        public float[] rowSeatOffsets;
        public int SeatsInRow(int row) => rowSeatCounts != null && row < rowSeatCounts.Length ? rowSeatCounts[row] : seatsPerRow;
        public Vector3 SeatFloor(int row,int seat)=>transform.TransformPoint(new Vector3((seat-(SeatsInRow(row)-1)*.5f)*seatSpacing + (rowSeatOffsets != null && row < rowSeatOffsets.Length ? rowSeatOffsets[row] : 0f),row*rowRise,-row*rowRun));
        public Vector3 ViewingDirection=>transform.forward;
        public int SeatCount
        {
            get
            {
                int count = 0;
                for (int row = 0; row < rows; row++) count += SeatsInRow(row);
                return count;
            }
        }
    }
}
