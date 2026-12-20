using UnityEngine;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    // Distance along the travel direction is v. Across the wave it is u.
    // Zero is the arena centre, even for rooms offset from the world origin.
    internal readonly struct TideRoute
    {
        readonly Vector3 center;
        readonly Vector2 half;
        public readonly Vector3 direction, across;
        public readonly float extent, width, gap;
        public static float HalfGap=>GameData.Wall.halfGap;

        public TideRoute(Rect bounds,Vector3 heading,float gapOffset)
        {
            center=new Vector3(bounds.center.x,0,bounds.center.y);
            half=bounds.size*.5f;
            direction=heading.normalized;
            across=new Vector3(-direction.z,0,direction.x);
            extent=half.x*Mathf.Abs(direction.x)+half.y*Mathf.Abs(direction.z);
            width=half.x*Mathf.Abs(across.x)+half.y*Mathf.Abs(across.z);
            float limit=Mathf.Max(0,width-HalfGap);
            gap=Mathf.Clamp(gapOffset,-limit,limit);
        }

        public float Lane(Vector3 p)=>Vector3.Dot(p-center,across);
        public float Along(Vector3 p)=>Vector3.Dot(p-center,direction);
        public Vector3 Point(float u,float v)=>center+across*u+direction*v;
        public bool SafeLane(float u)=>Mathf.Abs(u-gap)<HalfGap;

        // Clip a wavefront or a lane to the room on both axes. Rays must start
        // just inside the edge, otherwise the perimeter itself acts as cover.
        static bool Clip(float start,float axis,float halfSize,ref float lo,ref float hi)
        {
            if(Mathf.Abs(axis)<.00001f) return Mathf.Abs(start)<=halfSize+.0001f;
            float a=(-halfSize-start)/axis, b=(halfSize-start)/axis;
            lo=Mathf.Max(lo,Mathf.Min(a,b));
            hi=Mathf.Min(hi,Mathf.Max(a,b));
            return lo<hi;
        }

        public bool Front(float v,out float lo,out float hi)
        {
            lo=-width; hi=width;
            return Clip(direction.x*v,across.x,half.x,ref lo,ref hi)
                && Clip(direction.z*v,across.z,half.y,ref lo,ref hi);
        }
        public bool LaneEnds(float u,out float lo,out float hi)
        {
            lo=-extent; hi=extent;
            return Clip(across.x*u,direction.x,half.x,ref lo,ref hi)
                && Clip(across.z*u,direction.z,half.y,ref lo,ref hi);
        }

        public Vector3 Origin(Vector3 target,float source)
        {
            float u=Lane(target);
            LaneEnds(u,out float lo,out float hi);
            return Point(u,Mathf.Clamp(source,lo+.02f,hi-.02f));
        }
    }
}
