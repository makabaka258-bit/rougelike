using System.Collections.Generic;
using UnityEngine;
using Apollo.KiteCombat;

// Read the very same colliders used by Floor and Anchor, after the horizontal
// expansion and the repair of sloped prisms. No new collision is introduced.
public sealed partial class KiteWalk
{
    sealed class Strand
    {
        public readonly EmberChisel stone=new();
        public int pieces;
        public void Block(Vector3 a,Vector3 b,Vector3 inward,float width,float bottom,float top,int colour)
        {
            Vector3 y=Vector3.up;
            var d=Vector3.Cross(y,b-a).normalized;
            float w=Vector3.Dot(d,inward)>0?width:-width;
            var a0=a+y*bottom;var b0=b+y*bottom;
            var a1=a+y*top;var b1=b+y*top;
            var side=d*w;
            stone.Quad(a1,b1,b1+side,a1+side,colour);
            stone.Quad(a0,a1,b1,b0,colour);
            stone.Quad(b0+side,b1+side,a1+side,a0+side,colour);
            stone.Quad(a0,a0+side,a1+side,a1,colour);
            stone.Quad(b0,b1,b1+side,b0+side,colour);
        }
        public void Lay(Vector3 a,Vector3 b,Vector3 inside,bool shore,int serial)
        {
            // Double course of bleached limestone and dark basalt. A narrow
            // brass stitch appears every few joints, never across a doorway.
            pieces++;
            var axis=(b-a).normalized;
            float width=shore?.235f:.185f;
            int colour=shore?0xDFBE86:0xBCA57B;
            Block(a,b,inside,width,-.108f,.102f,0x354649);
            Block(a+axis*.012f,b-axis*.012f,inside,width,.101f,.154f,colour);
            Block(a+inside*width,b+inside*width,inside,.037f,-.05f,.076f,0x394645);
            if(serial%4==0&&(b-a).sqrMagnitude>.24f)
                Block(a+axis*.091f,a+axis*.168f,inside,width,.154f,.173f,0xAC6927);
        }
    }

    void MarkBoundaries(Transform town)
    {
        var groups=new Dictionary<Vector3Int,Strand>();
        var used=new HashSet<Vector3Int>();
        int shores=0,walls=0,gaps=0;
        float metres=0;
        foreach(var box in FindObjectsByType<BoxCollider>())
        {
            if(!box.enabled||box.isTrigger||box.gameObject.layer!=0)continue;
            bool shore=box.name is "Walkable" or "Towpath" or "Road";
            if(!shore && box.name is not ("House wall" or "Retaining wall" or "Building footprint" or
                "Olive roots" or "Occupied plot" or "Course" or "Low parapet" or "Pier" or "Cover" or
                "Breakable" or "Half cover" or "Granary" or "Atelier" or "Mint wall" or "Pallet"))continue;
            var t=box.transform;
            var mid=t.TransformPoint(box.center+Vector3.up*(box.size.y*.5f));
            var x=t.TransformVector(Vector3.right*(box.size.x*.5f));
            var z=t.TransformVector(Vector3.forward*(box.size.z*.5f));
            if(!shore)
            {
                if(box.bounds.min.y< -2.8f||box.bounds.min.y>9)continue;
                mid.y=box.bounds.min.y;
            }
            for(int j=0;j<4;j++)
            {
                var forward=(j<2?z:x)*(j%2==0?1:-1);
                var side=j<2?x:z;
                var dir=Blocks.Flat(forward).normalized*(shore?-1:1);
                var start=mid+forward-side;
                var across=side*2;
                if(across.sqrMagnitude<.0324f)continue;
                int n=Mathf.CeilToInt(across.magnitude/.36f);
                Vector3 open=default,prev=default;
                int run=0;
                void End()
                {
                    if(run<=0)return;
                    run=0;
                    var delta=prev-open;
                    float length=delta.magnitude;
                    if(length<.27f)return;
                    int blocks=Mathf.Max(1,Mathf.RoundToInt(length/1.12f));
                    for(int i=0;i<blocks;i++)
                    {
                        var a=open+delta*(i/(float)blocks);
                        var b=open+delta*((i+1)/(float)blocks);
                        var p=(a+b)*.5f;
                        var key=new Vector3Int(Mathf.RoundToInt(p.x*5),Mathf.RoundToInt(p.y*6),Mathf.RoundToInt(p.z*5));
                        if(!used.Add(key))continue;
                        // Store in world scale. The child transform cancels the
                        // survey stretch when the combined mesh is installed.
                        int deck=p.y>2?1:0;
                        var cell=new Vector3Int(Mathf.FloorToInt(p.x/22),deck,Mathf.FloorToInt(p.z/22));
                        if(!groups.TryGetValue(cell,out var batch))groups[cell]=batch=new Strand();
                        batch.Lay(a,b,dir,shore,i);
                        metres+=(b-a).magnitude;
                        if(shore)shores++;else walls++;
                    }
                }
                for(int k=0;k<n;k++)
                {
                    var a=start+across*(k/(float)n);
                    var b=start+across*((k+1)/(float)n);
                    var p=(a+b)*.5f;
                    // If a neighbouring tile or stairs continues the floor,
                    // this seam is passable and must not carry a kerb.
                    if(shore)
                    {
                        if(!Floor(p+dir*.135f,out var top)||Mathf.Abs(top.y-p.y)>.13f||
                            Floor(p-dir*.105f,out _)||Floor(p-dir*.315f,out _)||
                            Physics.CheckSphere(p+Vector3.up*.54f,.188f,CombatRoom.Walls))
                        {End();continue;}
                        if(Floor(p-dir*.055f,out _)){gaps++;End();continue;}
                    }
                    else
                    {
                        if(!Physics.Raycast(p+dir*.207f+Vector3.up*.88f,Vector3.down,out var hit,1.9f,CombatRoom.Walls)
                            ||hit.collider.name is not ("Walkable" or "Towpath" or "Road")||hit.point.y>box.bounds.max.y-.22f)
                        {End();continue;}
                        a.y=b.y=hit.point.y+.012f;
                    }
                    if(run>0&&Mathf.Abs(prev.y-a.y)>.07f)End();
                    if(run++==0)open=a;
                    prev=b;
                }
                End();
            }
        }
        foreach(var pair in groups)
        {
            var mesh=pair.Value.stone.Bake("Dressed margins");craftMeshes.Add(mesh);
            var t=new GameObject("Quay · dressed margin").transform;
            t.SetParent(town,false);t.localScale=new Vector3(1/Span,1,1/Span);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=ceramic;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(pair.Key.y==1)overpass.Lift(r);
        }
        Debug.Log($"B21 curbs {shores} shore, {walls} obstacles, {groups.Count} sectors, {metres:F0}m, open seams skipped {gaps}");
    }
}
