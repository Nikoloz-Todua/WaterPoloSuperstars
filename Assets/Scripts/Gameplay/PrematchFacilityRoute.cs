using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo
{
    /// <summary>Venue-relative dry routes and entry regions for presentation only.</summary>
    internal sealed class PrematchFacilityRoute
    {
        public readonly Bounds Water;
        public readonly Vector3 Along, Across;
        public readonly Vector3 FieldCenter;
        public readonly float Length, Width, FieldHalfLength, FieldHalfWidth;
        readonly Vector3[] access = new Vector3[2];
        readonly float[] coping = new float[2];
        readonly float[] deckStep = {1.03f,1.03f};
        readonly float[] deckTop = {float.NaN, float.NaN};
        public readonly Vector3[] Inward = new Vector3[2];
        public readonly float[] Half = new float[2];

        public PrematchFacilityRoute(Renderer surface, PoolBounds field, VenueTeamFacility[] facilities, Vector3 ceremony)
        {
            Water=surface.bounds;
            var first=DefendedGoal(facilities[0]).transform.position;
            var second=DefendedGoal(facilities[1]).transform.position;
            var axis=Vector3.ProjectOnPlane(second-first,Vector3.up);
            FieldCenter=(first+second)*.5f;
            FieldCenter.y=field.Waterline;
            Along=axis.normalized;
            if(Vector3.Dot(ceremony-FieldCenter,Along)>0f) Along=-Along;
            Across=Vector3.Cross(Vector3.up,Along);
            Length=HalfExtent(surface,Along);
            Width=HalfExtent(surface,Across);
            FieldHalfLength=Mathf.Min(field.Length*.5f,axis.magnitude*.5f);
            FieldHalfWidth=field.Width*.5f;
            // Read the existing walkable deck surface independently of its rail and colour strips.
            var platforms=GameObject.Find("Elevated Referee Platforms");
            var decks=platforms!=null ? platforms.GetComponentsInChildren<MeshRenderer>() : System.Array.Empty<MeshRenderer>();
            foreach(var facility in facilities)
            {
                int side=(int)facility.CurrentTeam;
                var bench=facility.bench.position;
                Vector3 defended=DefendedGoal(facility).transform.position;
                access[side]=facility.waterEntry!=null?facility.waterEntry.position:bench;
                Half[side]=Mathf.Sign(Vector3.Dot(defended-FieldCenter,Along));
                Inward[side]=-Across*Mathf.Sign(Vector3.Dot(bench-Water.center,Across));
                float sign=-Vector3.Dot(Inward[side],Across);
                coping[side]=Vector3.Dot(Water.center-FieldCenter,Across)+sign*Width;
                foreach(var deck in decks)
                {
                    if(!deck.name.EndsWith("Non Slip Walking Deck",System.StringComparison.Ordinal)) continue;
                    float centre=Vector3.Dot(deck.bounds.center-FieldCenter,Across);
                    if(centre*sign<=0f) continue;
                    float extent=HalfExtent(deck,Across);
                    coping[side]=centre-sign*extent;
                    deckStep[side]=extent*1.20f;
                    deckTop[side]=deck.bounds.max.y;
                    break;
                }
            }
        }

        public static GoalMouth DefendedGoal(VenueTeamFacility facility) =>
            (facility.CurrentTeam==PrototypeTeam.Blue?facility.blue:facility.white)?.DefendedGoal;

        static float HalfExtent(Renderer surface,Vector3 direction)
        {
            var extents=surface.localBounds.extents;
            var world=surface.localToWorldMatrix;
            return Mathf.Abs(Vector3.Dot(direction,world.MultiplyVector(Vector3.right*extents.x)))+
                Mathf.Abs(Vector3.Dot(direction,world.MultiplyVector(Vector3.forward*extents.z)))+
                Mathf.Abs(Vector3.Dot(direction,world.MultiplyVector(Vector3.up*extents.y)));
        }

        public Vector3 Lip(int side,int index,int count,float deck)
        {
            float accessDepth=FieldLocal(access[side],side).y;
            float furthest=Mathf.Min(FieldHalfLength-1.10f,accessDepth-.65f);
            float closest=Mathf.Max(1.6f,furthest-1.55f*(count-1));
            float distance=Mathf.Lerp(closest,furthest,index/(float)Mathf.Max(1,count-1));
            return FieldPoint(side,coping[side],distance,float.IsNaN(deckTop[side]) ? deck : deckTop[side]);
        }

        public bool Contains(Vector3 point, int side)
        {
            var local=FieldLocal(point,side);
            return Mathf.Abs(local.x)<=FieldHalfWidth && local.y>0f && local.y<=FieldHalfLength;
        }

        public bool ContainsWater(Vector3 point) => Mathf.Abs(Vector3.Dot(point-Water.center,Across))<Width &&
            Mathf.Abs(Vector3.Dot(point-Water.center,Along))<Length;

        public Vector2 FieldLocal(Vector3 point,int side)
        {
            Vector3 offset=point-FieldCenter;
            return new Vector2(Vector3.Dot(offset,Across),Vector3.Dot(offset,Along)*Half[side]);
        }

        public Vector3 FieldPoint(int side,float lateral,float halfDistance,float y)
        {
            var point=FieldCenter+Across*lateral+Along*(halfDistance*Half[side]);
            point.y=y;
            return point;
        }

        public float ShortWall(int side) => Vector3.Dot(Water.center - FieldCenter, Along) * Half[side] + Length;

        public Vector3 ReserveStation(int side, int index, float waterline)
        {
            float max = Mathf.Min(FieldHalfWidth - .8f, Width - .95f);
            float inner = 3.05f;
            float lateral = index < 4 ? -Mathf.Lerp(max, inner, index / 3f) :
                Mathf.Lerp(inner, max, (index - 4) / 3f);
            return FieldPoint(side, lateral, Mathf.Lerp(FieldHalfLength + .30f, ShortWall(side), .53f), waterline);
        }

        public Vector3 DeckMark(Vector3 lip,int side) => lip-Inward[side]*deckStep[side];

        public Vector3 ApproachStart(Vector3 deckMark,int side,Vector3 processionDirection)
        {
            Vector3 outside=-Inward[side];
            // After the establishing cut, reveal each group in its own facility's inside deck aisle.
            bool takesLongerRoute=Vector3.Dot(processionDirection,outside)<0f;
            float remaining=takesLongerRoute?5.10f:2.65f;
            return deckMark+Along*Half[side]*remaining;
        }

    }
}
