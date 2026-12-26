using UnityEngine;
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
        var tint=new Material(Resources.Load<Shader>("Ember/Relief"));
        tint.color=new Color(1,0,1);tint.SetFloat("_Kind",6);
        witness.GetComponent<MeshRenderer>().sharedMaterial=tint;
        witness.transform.localScale=new Vector3(.72f,1.12f,1);
        foreach(var r in room.Player.GetComponentsInChildren<Renderer>())r.enabled=false;
        var crop=new Texture2D(48,60,TextureFormat.RGB24,false);
        var rt=RenderTexture.GetTemporary(640,360,24);
        var old=RenderTexture.active;
        int samples=0,worst=int.MaxValue,best=0;
        Vector3 at=Vector3.zero;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        foreach(var route in new[]{west,high,strand,stair,bypass,quay,low,chime,ledge,north,reach})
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
                    samples++;
                    cam.targetTexture=null;RenderTexture.active=old;
                    if(samples%16==0)yield return null;
                }
            }
        }
        Debug.Log($"B19 sight frames {samples}, min {worst}, peak {best}, weakest {at}, audit ms {timer.ElapsedMilliseconds}");
        Destroy(witness);Destroy(tint);Destroy(crop);
        RenderTexture.ReleaseTemporary(rt);
    }
}
