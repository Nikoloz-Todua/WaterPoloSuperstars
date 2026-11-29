using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo
{
    /// <summary>Venue-relative dry routes and entry regions for presentation only.</summary>
    internal sealed class PrematchFacilityRoute
    {
        public readonly Bounds Water;
        public readonly Vector3 Along, Across;
        public readonly float Length, Width;
        public readonly Vector3[] Facilities = new Vector3[2];
        public readonly Vector3[] Inward = new Vector3[2];
        public readonly float[] Half = new float[2];

        public PrematchFacilityRoute(Renderer surface, VenueTeamFacility[] facilities, Vector3 ceremony)
        {
            Water=surface.bounds;
            Along=Water.size.z>=Water.size.x ? Vector3.forward : Vector3.right;
            if(Vector3.Dot(ceremony-Water.center,Along)>0f) Along=-Along;
            Across=Vector3.Cross(Vector3.up,Along);
            Length=Mathf.Abs(Vector3.Dot(Water.extents,Along));
            Width=Mathf.Abs(Vector3.Dot(Water.extents,Across));
            foreach(var facility in facilities)
            {
                int side=(int)facility.CurrentTeam;
                var bench=facility.bench.position;
                var tactics=side==0 ? facility.blue : facility.white;
                Vector3 defended=tactics!=null && tactics.DefendedGoal!=null ? tactics.DefendedGoal.transform.position : bench;
                Facilities[side]=bench;
                Half[side]=Mathf.Sign(Vector3.Dot(defended-Water.center,Along));
                Inward[side]=-Across*Mathf.Sign(Vector3.Dot(bench-Water.center,Across));
            }
        }

        public Vector3 Lip(int side,int index,int count,float deck)
        {
            float centre=Mathf.Abs(Vector3.Dot(Facilities[side]-Water.center,Along));
            float spread=(count-1)*.55f;
            centre=Mathf.Clamp(centre,spread+4f,Length-spread-1.2f);
            float lane=Half[side]*centre+spread-index*1.10f;
            return At(-Inward[side]*Width+Along*lane,deck);
        }

        public bool Contains(Vector3 point, int side)
        {
            Vector3 local=point-Water.center;
            return Mathf.Abs(Vector3.Dot(local,Across))<Width &&
                Mathf.Abs(Vector3.Dot(local,Along))<Length &&
                Vector3.Dot(local,Along)*Half[side]>0f;
        }

        public Vector3[] Transit(Vector3 from,Vector3 lead,Vector3 lip,int side,Vector3 outward)
        {
            var outside=-Inward[side];
            float deck=from.y;
            bool away=Vector3.Dot(outward,outside)<0f;
            // The turn onto the uninterrupted inner deck is made beyond the end of the boards.
            float apron=Length+(away?2.35f:1.70f);
            float aisle=Width+(away?.61f:1.22f);
            var turn=lead+outward*.68f;
            var apronTurn=At(outside*Vector3.Dot(turn-Water.center,outside)-Along*apron,deck);
            var corner=At(outside*aisle-Along*apron,deck);
            var site=lip+outside*(aisle-Width);
            return new[]{from,turn,apronTurn,corner,site};
        }

        Vector3 At(Vector3 offset,float y)
        {
            var point=Water.center+offset;
            point.y=y;
            return point;
        }
    }
}
