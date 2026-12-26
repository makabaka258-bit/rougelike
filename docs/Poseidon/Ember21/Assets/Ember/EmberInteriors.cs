using System.Collections.Generic;
using UnityEngine;

// Survey-space architectural sections. All pieces are opaque. Near walls stay
// open at street level. The upper deck is tied to the height of the stairs.
// Survey coordinates are the original unscaled KiteTrial plan.
public sealed partial class KiteWalk
{
    // Storeys are resolved by elevation. No room rectangle, actor ray or guard
    // updates the state of an individual facade once a street has been built.
    sealed class Storey
    {
        readonly List<Renderer> shell=new();
        readonly List<Renderer> cutaway=new();
        public bool Inside { get; private set; }
        public void Lift(Renderer item)
        {
            shell.Add(item);
            if(Inside)item.forceRenderingOff=true;
        }
        public void KeepWhenOpen(Renderer item)
        {
            cutaway.Add(item);
            item.forceRenderingOff=true;
        }
        public void Fixed(bool off)
        {
            if(off==Inside)return;
            Inside=off;
            foreach(var r in shell)r.forceRenderingOff=off;
            foreach(var r in cutaway)r.forceRenderingOff=!off;
        }
        public void Tag(MaterialPropertyBlock block)
        {
            foreach(var r in shell)r.SetPropertyBlock(block);
        }
        public void CapOnDeck(Storey deck)
        {
            foreach(var r in cutaway)deck.Lift(r);
        }
    }

    readonly Storey courtyards=new(),overpass=new(),eastLanding=new(),horizon=new(),infirmary=new();
    bool roofReached;
    float opening;
    static readonly int Ceiling=Shader.PropertyToID("_EmberCeiling");
    static readonly int Deck=Shader.PropertyToID("_EmberDeck");
    static readonly int Height=Shader.PropertyToID("_EmberHeight");
    Material limeWash, verdigris;
    bool distant;

    // Use the actual masonry footprint, including its door gaps. The cut face
    // receives a dressed cap and a narrow painted course, not a see-through wall.
    void Parapet(Storey zone,Renderer wall,float floor=0)
    {
        zone.Lift(wall);
        var b=wall.bounds;
        if(b.size.y<.12f||b.min.y>floor+.86f)return;
        var mf=wall.GetComponent<MeshFilter>();
        if(!mf || !mf.sharedMesh || mf.sharedMesh.name!="Cube")return;
        void Course(float bottom,float top,float lip,Material finish)
        {
            var g=new GameObject("Interior · sill");
            var t=g.transform;
            t.SetParent(wall.transform,false);
            t.localPosition=new Vector3(0,((top+bottom)*.5f-b.center.y)/b.size.y,0);
            t.localScale=new Vector3(1+lip/b.size.x,(top-bottom)/b.size.y,1+lip/b.size.z);
            g.AddComponent<MeshFilter>().sharedMesh=mf.sharedMesh;
            var mesh=g.AddComponent<MeshRenderer>();mesh.sharedMaterial=finish;
            zone.KeepWhenOpen(mesh);
        }
        Course(floor,floor+.53f,0,wall.sharedMaterial);
        Course(floor+.53f,floor+.59f,.02f,verdigris);
        Course(floor+.59f,floor+.69f,.07f,limeWash);
    }

    void InstallInteriors(Transform town)
    {
        var shader=Resources.Load<Shader>("Ember/Relief");
        limeWash=new Material(shader){color=new Color32(223,202,164,255),enableInstancing=true};
        verdigris=new Material(shader){color=new Color32(39,103,110,255),enableInstancing=true};
        limeWash.SetFloat("_Block",1);
        verdigris.SetFloat("_Kind",2);
        foreach(var r in town.GetComponentsInChildren<MeshRenderer>())
        {
            if(!r.enabled)continue;
            var root=r.transform;
            while(root.parent!=town)root=root.parent;
            string group=root.name,part=r.name;
            var b=r.bounds;
            var p=b.center;
            float x=p.x/Span,z=p.z/Span;
            if(part is "Tide guide" or "Glazed trail"){r.enabled=false;continue;}
            if(group=="Loom bank / lower street")
            {
                // Camera faces NW. South and east are the two foreground
                // facades; preserve the far wall, door jambs and furniture.
                bool loom=x< -70;
                float front=loom?13.6f:16.19f;
                float side=loom?-74.58f:-56.7f;
                var floor=courtyards;
                if(part=="Doric foot"||b.max.y<.55f)continue;
                bool nearFace=Mathf.Abs(z-front)<.43f || Mathf.Abs(x-side)<.38f;
                bool hanging=part is "Clothesline" or "Drying cloth" or "Narrow shutter"
                    or "Windowsill" or "Strut" or "Brass bracket" or "Lamp glass" or "Woven border";
                if(nearFace||hanging&&z<front+.62f)
                {
                    if(part=="Course")Parapet(floor,r);
                    else if(part!="Pottery counter")floor.Lift(r);
                }
                else if(part=="Mantel"||part=="Architrave")floor.Lift(r);
                continue;
            }
            if(group=="Salt bread / lower rooms")
            {
                if(part=="Doric foot"||b.max.y<.51f)continue;
                bool south=Mathf.Abs(z-16.38f)<.45f;
                bool east=Mathf.Abs(x+36.78f)<.36f;
                bool centre=Mathf.Abs(x+42.07f)<.34f && z<26.94f;
                if(part is "Beam" or "Door head" or "Lintel" or "Pulley"){courtyards.Lift(r);continue;}
                if(south||east||centre)
                {
                    if(part=="Course")Parapet(courtyards,r);
                    else if(part=="Band"||part=="Course cap")courtyards.Lift(r);
                }
                else if(Mathf.Abs(z-27.44f)<.31f&&x<-41.6f)
                {
                    if(part=="Course")Parapet(courtyards,r);
                    else if(part=="Band"||part=="Course cap")courtyards.Lift(r);
                }
                continue;
            }
            if(group=="Bell ledge")
            {
                if(x>42&&x<55&&z<47.61f)overpass.Lift(r);
                continue;
            }
            if(group.StartsWith("Loft /",System.StringComparison.Ordinal))
            {
                // The stair runs must remain visible from both floors.
                bool west=x< -86.16f&&z<22.21f;
                bool east=x> -55.89f&&x< -52.1f&&z<20.66f;
                if(east){eastLanding.Lift(r);continue;}
                if(west)continue;
                overpass.Lift(r);
                continue;
            }
            if(group.StartsWith("Overway /",System.StringComparison.Ordinal))
            {
                bool ramp=x> -16.23f&&x< -11.75f&&z<24.06f;
                if(ramp)continue;
                if(group=="Overway / infirmary"&&Mathf.Abs(x-3.67f)<.36f&&z>35.9f&&z<43.1f)
                {
                    if(part=="Course"&&b.min.y>7f){Parapet(infirmary,r,7.48f);continue;}
                    if(part is "Course cap" or "Band" or "Lintel"){infirmary.Lift(r);continue;}
                }
                if(b.max.y>1.55f)overpass.Lift(r);
                continue;
            }
            // Hanging supports are read as parts of one arch. Remove the
            // full span and its pins, never a disc through a rib or a cloth.
            if(group=="Ketos / the votive spring"){horizon.Lift(r);continue;}
            if(group=="Ketos / spine and load bearing ribs" && part is
                "Costal arch" or "Broken rib" or "Scored bronze" or "Bronze pin" or "Temple banner" or "Apophysis" or "Broken foot" or "Retaining collar")
            {horizon.Lift(r);continue;}
            if(group=="Keystone / load path" && part is not ("Sea rock" or "Salt crust" or "Pedestal"))
            {horizon.Lift(r);continue;}
            if(group=="Mooring / over the aqueduct")
            {
                if(part is "Rib of supplicants" or "Scored bronze" or "Bronze pin" or "Infirmary truss"
                    or "Drainage brace" or "Throat brace" or "Saddle" or "Landing stay")
                    horizon.Lift(r);
                else if(x< -30&&z<16.2f)courtyards.Lift(r);
                continue;
            }
            if(group=="Casting vault"&&part is not ("Sea rock" or "Salt crust"))
            {horizon.Lift(r);continue;}
            if(group=="Scree / cliff trails"&&x> -41.8f&&x< -32&&z>8&&z<17.75f&&b.max.y>.6f)
            {courtyards.Lift(r);continue;}
        }
        infirmary.CapOnDeck(overpass);
    }

    // Projection audit uses both actual storeys. At street level only the
    // top flight of the saffron stairs passes in front of the covered alley.
    void ResolveDeck(bool upper,bool overview)
    {
        horizon.Fixed(!overview);
        courtyards.Fixed(!overview);
        infirmary.Fixed(!overview);
        overpass.Fixed(!overview&&!upper);
        eastLanding.Fixed(!overview&&!upper);
    }
    void PrepareDeck()
    {
        var block=new MaterialPropertyBlock();
        block.SetFloat(Deck,1);overpass.Tag(block);
        block.SetFloat(Deck,2);eastLanding.Tag(block);
        eastLanding.Fixed(false);
    }

    // A single opaque section travels in from the far edge during the climb.
    // All roof pieces, their trim and their shadows share the same plane.
    // The two crossing heights are a metre apart, including during reversal.
    void ResolveVisibility(float surveyRatio,float dt)
    {
        distant=surveyRatio>(distant&&!snapView?.46f:.7f);
        var level=here.y;
        bool jump=snapView||screening&&!filming&&!continuity;
        if(jump)roofReached=level>=2.25f;
        else if(level>1.88f)roofReached=true;
        else if(level<.88f)roofReached=false;
        float target=roofReached||distant?1:0;
        opening=jump?target:Mathf.MoveTowards(opening,target,dt*3.15f);
        // Complete the reveal ahead of a fast dash onto the landing.
        if(!distant&&surveyRatio<.01f)
        {
            opening=Mathf.Max(opening,Mathf.InverseLerp(2.08f,3.03f,level));
            opening=Mathf.Min(opening,Mathf.InverseLerp(.08f,.8f,level));
        }
        float slide=Mathf.SmoothStep(0,1,opening);
        var up=cam.transform.up;
        float edge=Vector3.Dot(cam.transform.position,up)+cam.orthographicSize*(1.13f-2.26f*slide);
        Shader.SetGlobalVector(Ceiling,new Vector4(up.x,up.y,up.z,edge));
        Shader.SetGlobalFloat(Height,opening>=1?1000:2.52f+slide*6.8f);
        horizon.Fixed(!distant);
        courtyards.Fixed(!distant);
        infirmary.Fixed(!distant);
        overpass.Fixed(opening<=0);
        foreach(var token in tokens)token.Value.forceRenderingOff=Found(token.Key);
    }

    void ReleaseInteriors()
    {
        ReleaseCraft();
        if(limeWash)Destroy(limeWash);
        if(verdigris)Destroy(verdigris);
    }
}
