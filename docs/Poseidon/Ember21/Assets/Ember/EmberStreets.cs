using UnityEngine;
using System.Collections.Generic;

public sealed partial class KiteWalk
{
    // Enlarge in plan only. Coordinates from KiteTrial remain in survey metres.
    internal const float Span=1.6f;
    static Vector3 Expand(Vector3 p) => new(p.x*Span,p.y,p.z*Span);
    static Vector3 P(float x,float z,float y=0) => new(x*Span,y,z*Span);
    Vector3 SurveyPoint => new(here.x/Span,here.y,here.z/Span);
    EmberLight sunlight;
    EmberCast cast;
    readonly Vector4[] rivals=new Vector4[3];
    readonly int[] watch={-1,-1,-1};
    float zoom=10.15f, zoomGoal=10.15f, cameraLevel;
    bool snapView;

    void BuildStreets()
    {
        var roots=gameObject.scene.GetRootGameObjects();
        var town=new GameObject("B19 / street plan");
        if(!testing)
        {
            cast=gameObject.AddComponent<EmberCast>();
            sunlight=cam.gameObject.AddComponent<EmberLight>();
            sunlight.Install();
            var market=town.AddComponent<EmberMarket>();
            market.Install();
            town.AddComponent<EmberLandmarks>().Install();
            foreach(var lamp in market.Lamps) sunlight.AddLamp(Expand(lamp));
        }
        foreach(var root in roots)
        {
            if(root==gameObject || root.GetComponent<Camera>() || root.GetComponent<Light>()) continue;
            root.transform.SetParent(town.transform,true);
        }
        town.transform.localScale=new Vector3(Span,1,Span);
        int ramps=0;
        // PhysX box shapes cannot represent a shear. Rebuild the prism along the
        // stretched top face, preserving the surface the controller actually samples.
        var physics=new GameObject("B19 / orthogonal slopes").transform;
        foreach(var box in town.GetComponentsInChildren<BoxCollider>())
        {
            var t=box.transform;
            if(Mathf.Abs(t.up.y)>.999999f) continue;
            var right=t.TransformVector(Vector3.right*box.size.x);
            var forward=t.TransformVector(Vector3.forward*box.size.z);
            var normal=Vector3.Cross(forward,right).normalized;
            var height=Vector3.Dot(t.TransformVector(Vector3.up*box.size.y),normal);
            var top=t.TransformPoint(box.center+Vector3.up*box.size.y*.5f);
            var replacement=new GameObject(box.name);
            replacement.layer=box.gameObject.layer;
            replacement.transform.SetParent(physics,false);
            replacement.transform.SetPositionAndRotation(top-normal*height*.5f, Quaternion.LookRotation(forward,normal));
            var shape=replacement.AddComponent<BoxCollider>();
            shape.size=new Vector3(right.magnitude,height,forward.magnitude);
            shape.sharedMaterial=box.sharedMaterial;
            shape.isTrigger=box.isTrigger;
            box.enabled=false;
            ramps++;
        }
        foreach(var h in halls) {h.at=Expand(h.at); h.entry=Expand(h.entry); h.exit=Expand(h.exit);}
        foreach(var line in new[]{west,low,high,north,reach,chime,ledge,strand,quay,stair,bypass,nook,inner,outer,loop})
            for(int i=0;i<line.Length;i++) line[i]=Expand(line[i]);
        BindJourney();
        Physics.SyncTransforms();
        Network();ChartPassages();
        if(!testing){BuildTrails();InstallInteriors(town.transform);DressRooms(town.transform);MarkBoundaries(town.transform);IndexFacade(town.transform);FixStreetProfile();PrepareDeck();DressWharves(town.transform);BuildSignals(town.transform);}
        Debug.Log($"B19 street plan x{Span} / slopes {ramps}");
    }

    void Follow()
    {
        if(testing)return;
        float t=Mathf.SmoothStep(0,1,survey);
        var dt=continuity?.047f:Mathf.Min(.05f,Time.unscaledDeltaTime);
        // Ease vertical steps only. The reticle stays on the correct horizontal plane.
        cameraLevel=snapView||screening&&!filming ? here.y : Mathf.Lerp(cameraLevel,here.y,1-Mathf.Exp(-16*dt));
        zoom=Mathf.Lerp(zoom,zoomGoal,1-Mathf.Exp(-10*dt));
        cam.transform.rotation=Quaternion.Euler(Mathf.Lerp(43,34,t),-45,0);
        var dir=cam.transform.forward;
        cam.nearClipPlane=.3f;
        cam.farClipPlane=120+315*t;
        cam.orthographicSize=Mathf.Lerp(Mathf.Max(zoom,13.5f/cam.aspect),Mathf.Max(67,104/cam.aspect),t);
        cam.transform.position=here+Vector3.up*(cameraLevel-here.y+.85f+t*4)
            +Apollo.KiteCombat.Blocks.Flat(dir).normalized*(t*32)-dir*(42+153*t);
        // Keep stable slots when one of several guards dies or retreats.
        for(int i=0;i<3;i++)
        {
            if(snapView){watch[i]=-1;rivals[i].w=0;}
            int j=watch[i];
            if(j<0)continue;
            var e=room.Enemies[j];
            if(e.Targetable&&Gap(here,e.transform.position)<19.8f)
            {
                var p=e.transform.position;
                rivals[i]=new Vector4(p.x,p.y,p.z,1);
            }
            else
            {
                rivals[i].w=Mathf.MoveTowards(rivals[i].w,0,dt*3);
                if(rivals[i].w<=0)watch[i]=-1;
            }
        }
        for(int j=0;j<room.Enemies.Count;j++)
        {
            var e=room.Enemies[j];
            if(!e.Targetable||System.Array.IndexOf(watch,j)>=0)continue;
            var p=e.transform.position;
            if(Gap(here,p)>18)continue;
            int index=System.Array.IndexOf(watch,-1);
            if(index<0)break;
            watch[index]=j;rivals[index]=new Vector4(p.x,p.y,p.z,1);
        }
        if(!map)cast.Tick(snapView?0:dt);
        ResolveVisibility(t,dt);
        GuideRoute();
        TrailFocus(t);
        sunlight.Focus(here,rivals,t,map);
        snapView=false;
    }
}
