using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class KiteWalk
{
    readonly MeshRenderer[] trails=new MeshRenderer[16];
    Material guideMat;
    float guideAlpha;
    void BuildTrails()
    {
        var shader=Resources.Load<Shader>("Ember/Guidance");
        guideMat=new Material(shader);
        UpdateTrail(1,west,high,strand,stair,chime);
        UpdateTrail(2,west,low,north,quay,ledge);
        UpdateTrail(3,west,high,reach,strand,bypass,chime,ledge);
        UpdateTrail(4,nook);
        for(int i=0;i<havens.Length;i++)UpdateTrail(i+10,havens[i]);
        for(int i=0;i<journey.Length;i++)UpdateTrail(i+5,journey[i]);
    }
    // One mesh per itinerary. Depth test prevents guidance through a roof.
    void UpdateTrail(int slot,params Vector3[][] paths)
    {
        var vertices=new List<Vector3>();
        var data=new List<Vector3>();
        var triangles=new List<int>();
        foreach(var path in paths)
        {
            float run=0;
            for(int j=1;j<path.Length;j++)
            {
                var from=path[j-1];
                var v=path[j]-from;
                float len=v.magnitude;
                int count=Mathf.CeilToInt(len/1.42f);
                if(path==west&&j<3)continue;
                if(path==west&&j==3){from=start;v=path[j]-from;len=v.magnitude;count=Mathf.CeilToInt(len/1.42f);}
                if(path==strand&&j<3)continue;
                if(slot==3&&path==high&&j>11)continue;
                var axis=v.normalized;
                var side=Vector3.Cross(Vector3.up,axis).normalized;
                for(int k=0;k<count;k++)
                {
                    var p=from+v*((k+.5f)/count);
                    if(Floor(p,out var tile))p=tile;
                    p.y+=.11f;
                    for(int part=0;part<2;part++)
                    {
                        float size=part==0?.137f:.089f;
                        int index=vertices.Count;
                        vertices.Add(p+axis*size*1.69f);
                        vertices.Add(p+side*size);
                        vertices.Add(p-axis*size*1.69f);
                        vertices.Add(p-side*size);
                        for(int l=0;l<4;l++)data.Add(new Vector3(run,part*2-1,0));
                        triangles.Add(index);triangles.Add(index+1);triangles.Add(index+2);
                        triangles.Add(index);triangles.Add(index+2);triangles.Add(index+3);
                    }
                    run+=len/count;
                }
            }
        }
        var old=trails[slot];
        var go=old?old.gameObject:new GameObject("Footpath "+slot);
        var mesh=old?go.GetComponent<MeshFilter>().sharedMesh:new Mesh();
        mesh.Clear();
        mesh.SetVertices(vertices);mesh.SetUVs(0,data);mesh.SetTriangles(triangles,0);
        if(old)return;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=guideMat;r.shadowCastingMode=ShadowCastingMode.Off;
        trails[slot]=r;
    }
    void TrailFocus(float t)
    {
        int focus=guide==StoryGuide?(itinerary!=null?15:Chapter+5):guide==LampGuide?10+selectedLamp:guide;
        for(int i=1;i<trails.Length;i++)if(trails[i])trails[i].enabled=!map&&(i==focus||i==4&&guide==2&&unlocked);
        float target=Count(true)>0?.12f:.95f;
        guideAlpha=screening&&!filming||snapView?target:Mathf.MoveTowards(guideAlpha,target,Time.deltaTime*3);
        guideMat.SetVector("_Guide",new Vector4(guide,guideAlpha*(1-t),0,0));
    }
    void ReleaseTrails()
    {
        foreach(var r in trails)if(r){Destroy(r.GetComponent<MeshFilter>().sharedMesh);Destroy(r.gameObject);}
        if(guideMat)Destroy(guideMat);
    }
}
