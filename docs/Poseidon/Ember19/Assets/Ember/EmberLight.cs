using System.Collections.Generic;
using UnityEngine;

// Built-in pipeline, orthographic camera. No per-renderer work during play.
[RequireComponent(typeof(Camera))]
public sealed class EmberLight : MonoBehaviour
{
    readonly List<Vector3> lamps=new();
    readonly Vector4[] nearest=new Vector4[6];
    readonly float[] distances=new float[6];
    readonly Dictionary<(Material,int,bool,bool),Material> palette=new();
    Material finish;
    Camera lens;
    Texture2D grain;
    float clock;
    public void AddLamp(Vector3 p)=>lamps.Add(p);
    public void Install()
    {
        lens=GetComponent<Camera>();
        lens.depthTextureMode|=DepthTextureMode.Depth;
        QualitySettings.antiAliasing=4;
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance=85;
        QualitySettings.shadowCascades=2;
        QualitySettings.shadowCascade2Split=.64f;
        lens.allowMSAA=true;
        lens.allowHDR=true;
        var sun=FindObjectsByType<Light>();
        foreach(var light in sun) if(light.shadows!=LightShadows.None)
        {
            RenderSettings.sun=light;
            light.shadows=LightShadows.Soft;
            light.shadowStrength=.86f;
            light.shadowBias=.038f;
            light.shadowNormalBias=.22f;
        }
        var shader=Resources.Load<Shader>("Ember/Relief");
        finish=new Material(Resources.Load<Shader>("Ember/Porcelain"));
        if(!shader || !shader.isSupported || !finish.shader.isSupported)
            throw new System.InvalidOperationException("Missing street shaders");
        int removed=0;
        foreach(var r in FindObjectsByType<MeshRenderer>())
        {
            var mat=r.sharedMaterial;
            if(!mat || !mat.name.StartsWith("M",System.StringComparison.Ordinal) || mat.name.Length!=7) continue;
            string label=r.name;
            switch(label)
            {
                // Static strips over the sea and coplanar fake shadows used to shimmer.
                case "Wind":case "Spindrift":case "Swell":case "Spray":case "Shadow":
                case "Broken tesserae":case "Spall":case "Salt grain":case "Haze":
                    r.enabled=false;removed++;continue;
                case "Crown":
                    r.transform.localScale*=.72f;break;
                case "Embers":case "Lamp":case "Lamp glass":
                    var p=r.bounds.center;
                    AddLamp(new Vector3(p.x*KiteWalk.Span,p.y,p.z*KiteWalk.Span));
                    break;
            }
            int kind=label switch
            {
                "Inner planks" or "Wooden leaf" or "Door boards" or "Slats" or "Oak table" or "Plank" or "Ship timber" or "Trunk"=>1,
                "Bronze pin" or "Scored bronze" or "Brass cap" or "Rivet" or "Threshold nail" or "Counterweight door"=>2,
                "Valance" or "Dyed sail" or "Temple banner" or "Drying cloth" or "Sunshade"=>3,
                "Herb" or "Fennel" or "Crown" or "Cypress" or "Samphire" or "Olive"=>4,
                "Water" or "Ripples" or "Rill"=>5,
                "Lamp glass" or "Embers" or "Lamp"=>6,
                _=>0
            };
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            bool block=mesh && mesh.name=="Cube" && r.bounds.size.sqrMagnitude<380;
            string root=r.transform.root.name;
            bool roof=(root.StartsWith("Loft /")||root.StartsWith("Overway /")||root=="Bell ledge") && r.bounds.min.y>2.25f;
            var key=(mat,kind,block,roof);
            if(!palette.TryGetValue(key,out var surface))
            {
                surface=new Material(shader){color=mat.color,enableInstancing=true};
                surface.SetFloat("_Kind",kind);
                surface.SetFloat("_Block",block?1:0);
                surface.SetFloat("_Deck",roof?1:0);
                palette.Add(key,surface);
            }
            r.sharedMaterial=surface;
        }
        Debug.Log($"B19 shared surfaces {palette.Count}, retired decorative strips {removed}");
        grain=Grain();
        Shader.SetGlobalTexture("_KiteGrain",grain);
    }

    static Texture2D Grain()
    {
        const int n=256;
        var texture=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
        var pixels=new Color32[n*n];
        var rng=new System.Random(7019);
        float Tile(float x,float y,int s)
        {
            float U(float a,float b)=>Mathf.PerlinNoise(23+a*s,42+b*s);
            return Mathf.Lerp(Mathf.Lerp(U(x,y),U(x-1,y),x),Mathf.Lerp(U(x,y-1),U(x-1,y-1),x),y);
        }
        for(int i=0;i<pixels.Length;i++)
        {
            float u=(i%n)/(float)n,v=(i/n)/(float)n;
            pixels[i]=new Color(.5f+(Tile(u,v,6)-.5f)*1.7f,.5f+(Tile(u,v,26)-.5f)*1.65f,(float)rng.NextDouble(),1);
        }
        texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
    }
    public void Focus(Vector3 feet,Vector4[] rivals,float survey,bool paused)
    {
        if(!paused)clock+=Time.deltaTime;
        var dir=lens.transform.forward;
        var f=Vector3.ProjectOnPlane(-dir,Vector3.up);
        Shader.SetGlobalVector("_KiteFeet",new Vector4(feet.x,feet.y,feet.z,1-survey));
        Shader.SetGlobalVector("_KiteView",new Vector4(f.normalized.x,f.normalized.z,f.magnitude,-dir.y));
        Shader.SetGlobalVectorArray("_KiteRival",rivals);
        Shader.SetGlobalFloat("_KiteClock",clock);
        for(int i=0;i<nearest.Length;i++){distances[i]=float.MaxValue;nearest[i]=Vector3.down*999;}
        foreach(var p in lamps)
        {
            float d=(feet-p).sqrMagnitude;
            int slot=0;
            while(slot<nearest.Length && d>=distances[slot])slot++;
            if(slot>=nearest.Length)continue;
            for(int i=nearest.Length-1;i>slot;i--){distances[i]=distances[i-1];nearest[i]=nearest[i-1];}
            distances[slot]=d;nearest[slot]=p;
        }
        Shader.SetGlobalVectorArray("_KiteLamp",nearest);
    }
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if(!finish || lens.orthographicSize>36){Graphics.Blit(source,destination);return;}
        int w=source.width/4,h=source.height/4;
        var a=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.DefaultHDR);
        var b=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.DefaultHDR);
        a.filterMode=b.filterMode=FilterMode.Bilinear;
        Graphics.Blit(source,a,finish,0);
        Graphics.Blit(a,b,finish,1);
        Graphics.Blit(b,a,finish,2);
        finish.SetTexture("_Halo",a);
        finish.SetFloat("_Meters",lens.orthographicSize*2/source.height);
        finish.SetFloat("_Range",lens.farClipPlane-lens.nearClipPlane);
        Graphics.Blit(source,destination,finish,3);
        RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
    }
    void OnDestroy()
    {
        foreach(var mat in palette.Values)Destroy(mat);
        if(finish)Destroy(finish);
        if(grain)Destroy(grain);
    }
}
