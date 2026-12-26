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


    sealed class Facing
    {
        public MeshRenderer mesh;
        public List<MeshRenderer> kit;
        public Matrix4x4 local;
        public Bounds box;
        public Vector3 stretch;
        public float top;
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
            if(!r.enabled||r.bounds.max.y<-.3f||r.name is "Counterweight door" or "Interior · sill")continue;
            if(r.name is "Quay · dressed margin" or "Worn tread" or "Worn carriageway" or "Terrace pavers" or "Floor" or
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

    // Compute the oblique profile of a street once. A moving actor, a guard
    // waking up, or a camera zoom must never change a facade's visibility.
    readonly Dictionary<MeshRenderer,float> lowered=new();
    void SurveyStreet(Vector3 feet)
    {
        if(!screens.TryGetValue(ProjectCell(feet),out var props))return;
        Vector3 look=Quaternion.Euler(43,-45,0)*Vector3.back;
        foreach(var part in props)
        {
            if(part.top<=feet.y+.44f||part.mesh.forceRenderingOff)continue;
            var bounds=part.box;
            bounds.Expand(part.stretch*.94f);
            var start=part.local.MultiplyPoint3x4(feet+Vector3.up*.61f);
            var dir=part.local.MultiplyVector(look);
            var rise=part.local.MultiplyVector(Vector3.up*.63f);
            if(!bounds.IntersectRay(new Ray(start,dir))&&
               !bounds.IntersectRay(new Ray(start+rise,dir))&&
               !bounds.IntersectRay(new Ray(start+2*rise,dir)))continue;
            void KeepBase(MeshRenderer r)
            {
                if(r.forceRenderingOff||r.bounds.max.y<feet.y+.44f)return;
                if(!lowered.TryGetValue(r,out var level)||level>feet.y)lowered[r]=feet.y;
            }
            KeepBase(part.mesh);
            if(part.kit!=null)foreach(var item in part.kit)KeepBase(item);
        }
    }

    // A rope, the two uprights and the hanging cloth are one object.
    // Resolve by support span so that no washing remains suspended in air.
    void CutDryingLines()
    {
        foreach(var pair in new List<KeyValuePair<MeshRenderer,float>>(lowered))
        {
            var item=pair.Key;
            if(item.name is not ("Drying post" or "Hanging line" or "Sunshade" or "Shirt"))continue;
            var pieces=item.transform.parent.GetComponentsInChildren<MeshRenderer>();
            foreach(var line in pieces)
            {
                if(line.name!="Hanging line")continue;
                var b=line.bounds;
                bool Belongs(MeshRenderer r)
                {
                    if(r.name is not ("Drying post" or "Hanging line" or "Shirt" or "Sunshade"))return false;
                    var p=r.bounds.center;
                    if(r.name=="Sunshade")p.z+=1.16f*Span;
                    return p.x>=b.min.x-.2f&&p.x<=b.max.x+.2f&&Mathf.Abs(p.z-b.center.z)<.24f;
                }
                if(!Belongs(item))continue;
                foreach(var part in pieces)if(Belongs(part))lowered[part]=pair.Value;
            }
        }
    }

    // Fit the entire assembly into the plinth. A cover's coping and
    // ornaments are sibling meshes, so clipping just the body leaves them
    // in mid-air. Mesh copies keep every original collider untouched.
    void FitCoverDetails()
    {
        foreach(var pair in new List<KeyValuePair<MeshRenderer,float>>(lowered))
        {
            var body=pair.Key;
            if(body.name is not ("Cover" or "Breakable"))continue;
            var b=body.bounds;
            var pieces=new List<MeshRenderer>{body};
            float top=b.max.y;
            foreach(var r in body.transform.parent.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled||r.name is not ("Stone" or "Coping" or "Binding" or "Socket"))continue;
                var p=r.bounds.center;
                if(p.x<b.min.x-.13f||p.x>b.max.x+.13f||p.z<b.min.z-.13f||p.z>b.max.z+.13f)continue;
                if(r.bounds.max.y<b.min.y||r.bounds.min.y>b.max.y+.7f)continue;
                top=Mathf.Max(top,r.bounds.max.y);pieces.Add(r);
            }
            float ratio=Mathf.Clamp01(.425f/Mathf.Max(.43f,top-pair.Value));
            foreach(var r in pieces)
            {
                var mf=r.GetComponent<MeshFilter>();
                if(!mf||!mf.sharedMesh||!mf.sharedMesh.isReadable)continue;
                var copy=Instantiate(mf.sharedMesh);craftMeshes.Add(copy);
                var vertices=copy.vertices;
                for(int j=0;j<vertices.Length;j++)
                {
                    var world=r.transform.TransformPoint(vertices[j]);
                    world.y=pair.Value+(world.y-pair.Value)*ratio;
                    vertices[j]=r.transform.InverseTransformPoint(world);
                }
                copy.vertices=vertices;copy.RecalculateNormals();copy.RecalculateBounds();
                mf.sharedMesh=copy;lowered.Remove(r);
            }
        }
    }

    void FixStreetProfile()
    {
        var paths=new List<Vector3[]> {west,low,high,reach,north,chime,ledge,strand,quay,stair,bypass,nook,inner,outer,loop};
        paths.AddRange(havens);
        AddAccessRoutes(paths);
        foreach(var hall in halls)paths.Add(new[]{hall.entry,hall.at,hall.exit});
        for(int deck=0;deck<=1;deck++)
        {
            ResolveDeck(deck==1,false);
            foreach(var path in paths)
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];
                int count=Mathf.CeilToInt(Vector3.Distance(a,b)/.37f);
                for(int j=0;j<=count;j++)
                {
                    var p=Vector3.Lerp(a,b,j/(float)count);
                    if(deck==0?p.y>2.9f:p.y<1.15f)continue;
                    if(Floor(p,out var spot))p=spot;
                    SurveyStreet(p);
                }
            }
            foreach(var p in posts)if((p.y>2)==(deck==1))SurveyStreet(p);
        }
        ResolveDeck(false,false);
        CutDryingLines();
        FitCoverDetails();
        var report=continuity?new System.Text.StringBuilder():null;
        foreach(var pair in lowered)
        {
            var r=pair.Key;
            var b=r.bounds;
            if(report!=null)report.AppendLine($"{r.name}\t{r.transform.parent?.name}\t{b.center.x/Span:F2}\t{b.center.z/Span:F2}\t{b.min.y:F2}\t{b.max.y:F2}\t{pair.Value:F2}");
            if(r.name=="Interior · sill"||r.name=="Counterweight door")continue;
            if(r.transform.parent?.name=="82 Lamps"&&Mathf.Abs(b.center.x/Span+80)<.2f&&b.center.z/Span>3.4f&&b.center.z/Span<4.1f)
            {
                // Keep the lamp shelf on the far wall. Recess just the west
                // corner where the exterior path crosses its projected top.
                var source=r.GetComponent<MeshFilter>();
                var copy=Instantiate(source.sharedMesh);craftMeshes.Add(copy);
                var points=copy.vertices;
                for(int n=0;n<points.Length;n++)if(points[n].x<0)points[n].x+=.213f;
                copy.vertices=points;copy.RecalculateBounds();source.sharedMesh=copy;
                continue;
            }
            LowerFace(r,pair.Value);
        }
        if(report!=null)System.IO.File.WriteAllText(System.IO.Path.Combine(OutputDir,"Fixed.tsv"),report.ToString());
        Debug.Log("B21 fixed oblique sight lines "+lowered.Count);
        screens.Clear();lowered.Clear();
    }

    void LowerFace(MeshRenderer r,float floor)
    {
        var b=r.bounds;
        if(b.max.y<floor+.46f)return;
        if(b.min.y>floor+.44f){r.enabled=false;return;}
        var source=r.GetComponent<MeshFilter>();
        if(!source||!source.sharedMesh||source.sharedMesh.name!="Cube"){r.enabled=false;return;}
        // Preserve the real collider. Compress just its visible plinth,
        // including the old material, without moving neighbouring props.
        var obj=new GameObject("Cut stone · "+r.name);
        var t=obj.transform;
        t.SetParent(r.transform,false);
        t.localScale=new Vector3(1,Mathf.Clamp01((floor+.43f-b.min.y)/b.size.y),1);
        t.localPosition=Vector3.up*((t.localScale.y-1)*.5f);
        obj.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
        var cut=obj.AddComponent<MeshRenderer>();cut.sharedMaterial=r.sharedMaterial;
        if(floor>2)overpass.Lift(cut);
        r.enabled=false;
    }
}
