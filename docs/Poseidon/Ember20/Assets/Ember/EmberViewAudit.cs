using UnityEngine;
using System.Collections.Generic;
using System.Collections;

// Only entered by -previewstreets. The witness is flat, camera-facing and
// depth-tested. Count its visible pixels at the actual character position.
public sealed partial class KiteWalk
{
    IEnumerator ViewAudit()
    {
        Begin();
        var witness=GameObject.CreatePrimitive(PrimitiveType.Quad);
        witness.GetComponent<Collider>().enabled=false;
        var all=FindObjectsByType<MeshRenderer>();
        var saved=new HashSet<string>();
        var output=System.IO.Path.GetDirectoryName(Application.dataPath)+"/Stills/";
        var tint=new Material(Resources.Load<Shader>("Ember/Relief"));
        tint.color=new Color(1,0,1);tint.SetFloat("_Kind",9);
        witness.GetComponent<MeshRenderer>().sharedMaterial=tint;
        witness.transform.localScale=new Vector3(.72f,1.12f,1);
        foreach(var r in room.Player.GetComponentsInChildren<Renderer>())r.enabled=false;
        var crop=new Texture2D(48,60,TextureFormat.RGBA32,false);
        var rt=RenderTexture.GetTemporary(640,360,24);
        var old=RenderTexture.active;
        sunlight.enabled=false;
        int samples=0,worst=int.MaxValue,best=0;
        Vector3 at=Vector3.zero;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var routes=new System.Collections.Generic.List<Vector3[]> {west,high,strand,stair,bypass,quay,low,chime,ledge,north,reach,inner,outer,loop};
        foreach(var hall in halls)routes.Add(new[]{hall.entry,hall.at,hall.exit,hall.at,hall.entry});
        Latch(true);routes.Add(nook);
        int occluded=0;
        foreach(var route in routes)
        {
            for(int i=1;i<route.Length;i++)
            {
                var a=route[i-1];var b=route[i];
                int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.6f);
                for(int j=0;j<n;j++)
                {
                    var p=Vector3.Lerp(a,b,j/(float)n);
                    if(Floor(p,out var floor))p=floor;
                    Place(p);Follow();
                    witness.transform.SetPositionAndRotation(here+Vector3.up*.85f,cam.transform.rotation);
                    cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                    crop.ReadPixels(new Rect(296,150,48,60),0,0,false);
                    var rgb=crop.GetRawTextureData<Color32>();
                    int count=0;
                    for(int k=0;k<rgb.Length;k++)if(rgb[k].r>195&&rgb[k].g<85&&rgb[k].b>180)count++;
                    if(count<worst){worst=count;at=here;}
                    best=Mathf.Max(best,count);
                    if(samples==0)Debug.Log($"QA witness full {count} size {cam.orthographicSize} at {here}");
                    if(count<238){
                        if(saved.Add("route-"+routes.IndexOf(route))||count==0&&saved.Add("zero")){
                            string names="";
                            var ray = new Ray(here+Vector3.up*.81f,-cam.transform.forward);
                            foreach(var r in all){
                                if(!r||!r.enabled||r.forceRenderingOff||!r.bounds.IntersectRay(ray))continue;
                                names+=" / "+r.name+" "+r.transform.parent?.name;
                            }
                            Debug.Log("QA blockers "+samples+names);
                            if(count<203){
                                var key=ProjectCell(here);
                                screens.TryGetValue(key,out var hs);
                                foreach(var hit in all){
                                    if(!hit||!hit.enabled||hit.forceRenderingOff||!hit.bounds.IntersectRay(ray)||hit.name is "Quad" or "Far range" or "Footpath 1")continue;
                                    var part=hs?.Find(s=>s.mesh==hit||s.kit!=null&&s.kit.Contains(hit));
                                    Debug.Log($"QA debug {samples} {hit.name} {hit.bounds} {key} {part?.mesh.name} bbox {part?.box} {part?.top} {part?.seen} {sightTick} {(part==null?"":part.local.MultiplyPoint3x4(here).ToString())}");
                                }
                            }
                            var check=new Texture2D(640,360,TextureFormat.RGB24,false);
                            check.ReadPixels(new Rect(0,0,640,360),0,0);check.Apply();
                            System.IO.File.WriteAllBytes(output+"Check"+samples+".png",check.EncodeToPNG());Destroy(check);
                        }
                        if(occluded<500)Debug.Log($"VIEW weak {routes.IndexOf(route)} {samples} visible={count} ({SurveyPoint.ToString("F2")})");
                        occluded++;
                    }
                    samples++;
                    cam.targetTexture=null;RenderTexture.active=old;
                    if(samples%16==0)yield return null;
                }
            }
        }
        Debug.Log($"B20 sight frames {samples}, min {worst}, peak {best}, weakest {at}, weak {occluded}, audit ms {timer.ElapsedMilliseconds}");
        Require(occluded==0&&samples>=3406,"line of sight regression");
        sunlight.enabled=true;Destroy(witness);Destroy(tint);Destroy(crop);
        RenderTexture.ReleaseTemporary(rt);
    }
}
