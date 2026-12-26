using UnityEngine;
using System.Collections.Generic;

// Whole-object occlusion for exterior props. At fixed pitch, a viewing ray
// lands on y=0 at a constant xz offset per metre of height. Index that
// footprint once; no physics colliders are introduced for visual props.
public sealed partial class KiteWalk
{
    const float CellExtent=6;
    const float SlopeProjection=.75828f;
    readonly Dictionary<Vector2Int,List<Facing>> screens=new();
    readonly List<Facing> suppressed=new();
    int sightTick;

    sealed class Facing
    {
        public MeshRenderer mesh;
        public List<MeshRenderer> kit;
        public void Show(bool state)
        {
            mesh.enabled=state;
            if(kit!=null)foreach(var item in kit)item.enabled=state;
        }
        public Matrix4x4 local;
        public Bounds box;
        public Vector3 stretch;
        public float top;
        public float until;
        public int seen;
        public int slot=-1;
    }
    static Vector2Int ProjectCell(Vector3 p)
    {
        return new Vector2Int(Mathf.FloorToInt((p.x-p.y*SlopeProjection)/CellExtent),
            Mathf.FloorToInt((p.z+p.y*SlopeProjection)/CellExtent));
    }
    void IndexFacade(Transform town)
    {
        var uprights=new Dictionary<(Transform,int,int),Facing>();
        var entries=new List<Facing>();
        foreach(var r in town.GetComponentsInChildren<MeshRenderer>())
        {
            if(!r.enabled||r.bounds.max.y<-.3f||r.name=="Counterweight door")continue;
            if(r.name is "Worn tread" or "Worn carriageway" or "Terrace pavers" or "Floor" or
                "Walkable" or "Road" or "Towpath" or "Water" or "Path" or "Coping" or
                "Stringer" or "Woven border" or "Inner planks" or "Roof deck" or "Rill")continue;
            var b=r.bounds;
            if(b.min.y>32||b.min.x>140||b.max.x< -182||b.min.z>150||b.max.z< -85)continue;
            var m=r.worldToLocalMatrix;
            var item=new Facing
            {
                mesh=r,local=m,box=r.localBounds,top=b.max.y,
                stretch=new Vector3(((Vector3)m.GetRow(0)).magnitude,
                    ((Vector3)m.GetRow(1)).magnitude,((Vector3)m.GetRow(2)).magnitude)
            };
            var root=r.transform.parent;
            if(root&&b.size.x<3&&b.size.z<3&&
              (root.name=="82 Lamps"||root.name=="87 Bars"||r.name is "Doric foot" or "Capital" or "Column" or "Drum" or "Column base"))
            {
                var key=(root,Mathf.RoundToInt(b.center.x*20),Mathf.RoundToInt(b.center.z*20));
                if(uprights.TryGetValue(key,out var assembly))
                {
                    assembly.kit.Add(r);
                    assembly.box.Encapsulate(b);
                    assembly.top=assembly.box.max.y;
                    continue;
                }
                item.kit=new List<MeshRenderer>();item.local=Matrix4x4.identity;
                item.stretch=Vector3.one;item.box=b;
                uprights.Add(key,item);
            }
            entries.Add(item);
        }
        foreach(var item in entries)
        {
            var b=item.kit==null?item.mesh.bounds:item.box;
            b.Expand(4.5f);
            // The projected X and Z have opposite height signs. The
            // lowest Z belongs to the foot, the lowest X to the crown.
            var min=new Vector2Int(ProjectCell(new Vector3(b.min.x,b.max.y,b.min.z)).x,ProjectCell(b.min).y);
            var max=new Vector2Int(ProjectCell(new Vector3(b.max.x,b.min.y,b.max.z)).x,ProjectCell(b.max).y);
            for(int x=min.x;x<=max.x;x++)
            for(int z=min.y;z<=max.y;z++)
            {
                var key=new Vector2Int(x,z);
                if(!screens.TryGetValue(key,out var list))screens[key]=list=new List<Facing>();
                list.Add(item);
            }
        }
    }

    void Shelter(Vector3 feet,float time)
    {
        if(!screens.TryGetValue(ProjectCell(feet),out var props))return;
        var look=-cam.transform.forward;
        foreach(var part in props)
        {
            if(part.top<=feet.y+.405f||part.seen==sightTick||part.mesh.forceRenderingOff)continue;
            var bounds=part.box;
            float pad=part.slot<0?.57f:.85f;
            bounds.Expand(part.stretch*(pad*2));
            var start=part.local.MultiplyPoint3x4(feet+Vector3.up*.48f);
            var dir=part.local.MultiplyVector(look);
            var rise=part.local.MultiplyVector(Vector3.up*.77f);
            if(!bounds.IntersectRay(new Ray(start,dir))&&
               !bounds.IntersectRay(new Ray(start+rise,dir))&&
               !bounds.IntersectRay(new Ray(start+2*rise,dir)))continue;
            part.seen=sightTick;
            part.until=time+.29f;
            if(part.slot>=0)continue;
            part.slot=suppressed.Count;suppressed.Add(part);
            part.Show(false);
        }
    }

    void SightLines()
    {
        sightTick++;
        float time=Time.unscaledTime;
        if(!distant)
        {
            Shelter(here,time);
            for(int i=0;i<rivals.Length;i++)if(rivals[i].w>.94f)Shelter(rivals[i],time);
        }
        for(int i=suppressed.Count-1;i>=0;i--)
        {
            var piece=suppressed[i];
            if(piece.seen==sightTick || (!screening||filming)&&!snapView&&!distant&&piece.until>time)continue;
            piece.Show(true);piece.slot=-1;
            int tail=suppressed.Count-1;
            if(i!=tail){suppressed[i]=suppressed[tail];suppressed[i].slot=i;}
            suppressed.RemoveAt(tail);
        }
    }
}
