using System.Collections.Generic;
using UnityEngine;

// Survey-space architectural sections. All pieces are opaque. Doorways,
// interior walls and roof decks switch at room boundaries, never per pixel.
// Survey coordinates are the original unscaled KiteTrial plan.
public sealed partial class KiteWalk
{
    sealed class Storey
    {
        readonly List<Renderer> shell=new();
        readonly List<Renderer> cutaway=new();
        readonly Rect entry;
        readonly float rise;
        public bool Inside { get; private set; }
        public Storey(float x0,float x1,float z0,float z1,float top)
        {
            entry=Rect.MinMaxRect(x0,z0,x1,z1);
            rise=top;
        }

        public void Lift(Renderer item)=>shell.Add(item);
        public void KeepWhenOpen(Renderer item)
        {
            cutaway.Add(item);
            item.forceRenderingOff=true;
        }

        bool lowered;
        public void Resolve(Vector3 at,bool overview,bool jump,bool removeWhole=false)
        {
            // Exit room farther out than entry. Backtracking or brushing the
            // threshold with the shoulder should never chatter the roof.
            float margin=Inside&&!jump?1.55f:0;
            bool show=!overview && at.y<rise+(Inside&&!jump?.45f:0)
                && at.x>=entry.xMin-margin && at.x<=entry.xMax+margin
                && at.z>=entry.yMin-margin && at.z<=entry.yMax+margin;
            bool open=show&&!removeWhole;
            bool off=show||removeWhole;
            if(off==Inside&&open==lowered)return;
            Inside=off;lowered=open;
            foreach(var r in shell)r.forceRenderingOff=off;
            foreach(var r in cutaway)r.forceRenderingOff=!open;
        }
    }

    readonly Storey weaving=new(-87.45f,-70.1f,9.1f,26.8f,1.88f);
    readonly Storey oars=new(-70.8f,-54.9f,12.8f,28.5f,2.45f);
    // Lift a whole staircase only while passing beneath its upper
    // landing. From the bottom step and on the climb it stays solid.
    readonly Storey eastLanding=new(-58.6f,-51.2f,16.85f,25.4f,1.67f);
    readonly Storey looms=new(-95,-50,5,39,2.06f);
    readonly Storey baking=new(-53,-33,12.1f,36.5f,2.71f);
    readonly Storey cellar=new(-48.4f,-40.4f,26.25f,33.3f,2.7f);
    readonly Storey belfry=new(40.9f,57.5f,32.3f,47.55f,2.18f);
    readonly Storey overpass=new(-59,43,5.7f,58,2.8f);
    readonly Storey horizon=new(-400,400,-300,300,80);
    readonly Storey infirmary=new(-7,7,33,45,13);
    Storey[] sections;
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
        sections=new[]{weaving,oars,eastLanding,looms,baking,cellar,belfry,overpass,horizon};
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
                var floor=loom?weaving:oars;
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
                if(part is "Beam" or "Door head" or "Lintel" or "Pulley"){baking.Lift(r);continue;}
                if(south||east||centre)
                {
                    if(part=="Course")Parapet(baking,r);
                    else if(part=="Band"||part=="Course cap")baking.Lift(r);
                }
                else if(Mathf.Abs(z-27.44f)<.31f&&x<-41.6f)
                {
                    if(part=="Course")Parapet(cellar,r);
                    else if(part=="Band"||part=="Course cap")cellar.Lift(r);
                }
                continue;
            }
            if(group=="Bell ledge")
            {
                if(x>42&&x<55&&z<47.61f)belfry.Lift(r);
                continue;
            }
            if(group.StartsWith("Loft /",System.StringComparison.Ordinal))
            {
                // The stair runs must remain visible from both floors.
                bool west=x< -86.16f&&z<22.21f;
                bool east=x> -55.89f&&x< -52.1f&&z<20.66f;
                if(east){eastLanding.Lift(r);continue;}
                if(west)continue;
                if(group=="Loft / violet")weaving.Lift(r);
                else if(group=="Loft / saffron")oars.Lift(r);
                else looms.Lift(r);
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
                else if(x< -30&&z<16.2f)baking.Lift(r);
                continue;
            }
            if(group=="Casting vault"&&part is not ("Sea rock" or "Salt crust"))
            {horizon.Lift(r);continue;}
            if(group=="Scree / cliff trails"&&x> -41.8f&&x< -32&&z>8&&z<17.75f&&b.max.y>.6f)
            {baking.Lift(r);continue;}
        }
    }

    void ResolveVisibility(float surveyRatio,float dt)
    {
        distant=surveyRatio>(distant&&!snapView?.46f:.7f);
        var point=SurveyPoint;
        foreach(var group in sections)group.Resolve(point,distant,snapView);
        infirmary.Resolve(point,distant,snapView,overpass.Inside);
        SightLines();
        foreach(var token in tokens)token.Value.forceRenderingOff=Found(token.Key);
    }

    void ReleaseInteriors()
    {
        ReleaseCraft();
        if(limeWash)Destroy(limeWash);
        if(verdigris)Destroy(verdigris);
    }
}
