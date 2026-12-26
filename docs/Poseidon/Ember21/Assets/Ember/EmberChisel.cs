using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

// Small, reusable faceted meshes. Each articulated bone has one shared mesh,
// not one draw per curl, leaf, leather strip or bronze fastener.
internal sealed class EmberChisel
{
    readonly List<Vector3> p=new();
    readonly List<Color32> c=new();
    readonly List<int> f=new();
    public static Color32 ColorOf(int hex)=>new((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    public void Tri(Vector3 a,Vector3 b,Vector3 d,int tint)
    {
        var color=ColorOf(tint);
        int first=p.Count;
        p.Add(a);p.Add(b);p.Add(d);
        for(int j=0;j<3;j++){f.Add(first+j);c.Add(color);}
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,int tint)
    {
        Tri(a,b,d,tint);
        Tri(a,d,e,tint);
    }
    static Vector3 Circle(float a,float x,float z)=>new(Mathf.Sin(a)*x,0,Mathf.Cos(a)*z);
    public void Lathe(Vector3 at, Quaternion rot,int count,int tint,params Vector3[] rings)
    {
        // Profiles are (horizontal radius, height, front-to-back radius).
        Vector3 Mark(Vector3 v,int j) => at+rot*(up*v.y+Circle((j+.5f)*2*PI/count,v.x,v.z));
        for(int i=0;i<count;i++)
        {
            if(rings[0].x>0)Tri(at+rot*(up*rings[0].y),Mark(rings[0],i+1),Mark(rings[0],i),tint);
            for(int j=1;j<rings.Length;j++)
            {
                var a=rings[j-1]; var b=rings[j];
                if(a.x==0)Tri(Mark(a,i),Mark(b,i+1),Mark(b,i),tint);
                else if(b.x==0)Tri(Mark(a,i),Mark(a,i+1),Mark(b,i),tint);
                else Quad(Mark(a,i),Mark(a,i+1),Mark(b,i+1),Mark(b,i),tint);
            }
            var last=rings[rings.Length-1];
            if(last.x>0)Tri(at+rot*(up*last.y),Mark(last,i),Mark(last,i+1),tint);
        }
    }
    public void Ball(Vector3 at,Vector3 r,int tint,int sides=8,Quaternion? rot=null)
    {
        Lathe(at,rot??Quaternion.identity,sides,tint,
            new(0,-r.y,0),new(r.x*.72f,-r.y*.68f,r.z*.72f),new(r.x,0,r.z),
            new(r.x*.74f,r.y*.65f,r.z*.74f),new(0,r.y,0));
    }
    public void Rod(Vector3 a,Vector3 b,float r,float end,int tint,int steps=7)
    {
        var d=b-a;
        if(d.sqrMagnitude<.00000001f)return;
        Lathe(a,Quaternion.FromToRotation(up,d),steps,tint,new(r,0,r),new(end,d.magnitude,end));
    }
    public void Box(Vector3 at,Vector3 size,int tint,Quaternion? rot=null)
    {
        Lathe(at,rot??Quaternion.identity,4,tint,
            new(size.x*.7071068f,-size.y*.5f,size.z*.7071068f),
            new(size.x*.7071068f,size.y*.5f,size.z*.7071068f));
    }
    public void Leaf(Vector3 root,Vector3 tip,Vector3 transverse,Vector3 crest,int baseColor,int glint)
    {
        var mid=Lerp(root,tip,.43f);
        var spine=mid+crest;
        Tri(root,mid-transverse,spine,baseColor);
        Tri(mid-transverse,tip,spine,baseColor);
        Tri(root,spine,mid+transverse,glint);
        Tri(mid+transverse,spine,tip,glint);
    }
    public Mesh Bake(string name)
    {
        var mesh=new Mesh{name=name};
        mesh.SetVertices(p);mesh.SetColors(c);mesh.SetTriangles(f,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        return mesh;
    }
}
