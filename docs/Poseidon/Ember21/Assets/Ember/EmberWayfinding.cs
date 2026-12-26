using System.Collections.Generic;
using UnityEngine;
using Apollo.KiteCombat;

// The player chart is deliberately separate from combat steering. Keep the
// designers' upper lanes, then cover open plazas with a sparse floor graph.
// Solve once on target change. Never path through the sealed granary.
public sealed partial class KiteWalk
{
    sealed class Waypoint
    {
        public Vector3 at;
        public float cost;
        public int next=-1;
        public readonly List<int> links=new();
    }
    readonly List<Waypoint> ways=new();
    readonly Dictionary<Vector2Int,List<int>> bins=new();
    static Vector2Int Cell(Vector3 p)=>new(Mathf.FloorToInt(p.x/4),Mathf.FloorToInt(p.z/4));
    Vector3[] itinerary;
    int tracked=-1;
    bool wasOpen;
    Vector3 instruction;
    float remaining;
    Vector3 noRouteFrom;
    bool noRoute;

    bool CanWalk(Vector3 a,Vector3 b)
    {
        if(!Passable(a,b))return false;
        var d=b-a;
        if(d.sqrMagnitude<.05f)return true;
        if(Physics.SphereCast(a+Vector3.up*.88f,.51f,d.normalized,out _,d.magnitude,CombatRoom.Walls))return false;
        // Anchor checks support from the previous foot height. A line
        // interpolated between storeys can incorrectly bridge a shelf.
        int samples=Mathf.CeilToInt(d.magnitude/.23f);
        var cross=Vector3.Cross(Vector3.up,d).normalized*.115f;
        float y=a.y;
        for(int k=1;k<=samples;k++)
        {
            var p=a+d*(k/(float)samples);p.y=y;
            if(!Floor(p,out var foot)||Mathf.Abs(foot.y-y)>.204f)return false;
            if(!Floor(foot+cross,out var left)||!Floor(foot-cross,out var right))return false;
            if(Mathf.Abs(foot.y-left.y)>.19f||Mathf.Abs(foot.y-right.y)>.19f)return false;
            y=foot.y;
        }
        return Mathf.Abs(b.y-y)<.155f;
    }
    void ChartPassages()
    {
        if(ways.Count>0)return;
        void Point(Vector3 v)
        {
            if(Physics.CheckSphere(v+Vector3.up*.87f,.49f,CombatRoom.Walls))return;
            var cell=Cell(v);
            var id=ways.Count;
            var w=new Waypoint{at=v};
            for(int z=cell.y-1;z<=cell.y+1;z++)
            for(int x=cell.x-1;x<=cell.x+1;x++)
            {
                if(!bins.TryGetValue(new Vector2Int(x,z),out var candidates))continue;
                foreach(int j in candidates)
                {
                    var d=(ways[j].at-v).sqrMagnitude;
                    if(d<.09f)return;
                    if(d<=15.8f)w.links.Add(j);
                }
            }
            for(int i=w.links.Count-1;i>=0;i--)
            {
                var other=ways[w.links[i]];
                if(CanWalk(v,other.at))other.links.Add(id);
                else w.links.RemoveAt(i);
            }
            if(!bins.TryGetValue(cell,out var bin))bins.Add(cell,bin=new List<int>());
            bin.Add(id);ways.Add(w);
        }
        foreach(var p in nodes)Point(p);
        foreach(var hall in halls){Point(hall.entry);Point(hall.at);Point(hall.exit);}
        for(float x=-109;x<=77;x+=1.65f)
        for(float z=-45;z<=87;z+=1.65f)
        {
            if(!Physics.Raycast(P(x,z,2.15f),Vector3.down,out var hit,4.5f,CombatRoom.Walls))continue;
            if(hit.collider.name is "Walkable" or "Road" or "Towpath")Point(hit.point);
        }
        Debug.Log("B21 footways "+ways.Count);
    }
    void AddAccessRoutes(List<Vector3[]> routes)
    {
        for(int i=0;i<havens.Length;i++)
        {
            var line=RouteTo(start,i);
            if(line!=null)routes.Add(line);
            for(int j=0;j<havens.Length;j++)if(i!=j)
            {
                line=RouteTo(Mooring(j),i);
                if(line!=null)routes.Add(line);
            }
        }
    }
    void SolveDestination(int index)
    {
        var target=Destination(index);
        var queue=new SortedSet<(float,int)>();
        for(int i=0;i<ways.Count;i++)
        {
            var w=ways[i];w.next=-1;
            float d=Vector3.Distance(w.at,target);
            w.cost=d<4.8f&&CanWalk(w.at,target)?d:float.PositiveInfinity;
            if(!float.IsInfinity(w.cost))queue.Add((d,i));
        }
        while(queue.Count>0)
        {
            var item=queue.Min;queue.Remove(item);
            int id=item.Item2;var w=ways[id];
            if(w.cost<item.Item1)continue;
            foreach(var k in w.links)
            {
                var other=ways[k];
                float distance=w.cost+Vector3.Distance(w.at,other.at);
                if(other.cost<=distance)continue;
                other.cost=distance;other.next=id;
                queue.Add((distance,k));
            }
        }
        tracked=index;wasOpen=unlocked;
    }

    // The closed gate was present at bake time. On leaving its vault, lead
    // straight through the actual opening before rejoining the street graph.
    Vector3[] RouteTo(Vector3 origin,int index)
    {
        if(tracked!=index||wasOpen!=unlocked)SolveDestination(index);
        var target=Destination(index);
        var p=origin;
        var line=new List<Vector3>{p};
        if(unlocked&&p.y<1&&p.z>27.36f*Span&&p.z<32.3f*Span&&p.x> -47.1f*Span&&p.x< -41.9f*Span)
        {
            var inside=P(-44.5f,29);
            if(CanWalk(p,inside)&&CanWalk(inside,nook[2]))
            {line.Add(inside);line.Add(nook[2]);p=nook[2];}
        }
        if(Gap(p,target)<12&&CanWalk(p,target)){line.Add(target);return line.ToArray();}
        int best=-1;
        float cost=float.PositiveInfinity;
        var cell=Cell(p);
        for(int z=cell.y-2;z<=cell.y+2;z++)
        for(int x=cell.x-2;x<=cell.x+2;x++)
        {
            if(!bins.TryGetValue(new Vector2Int(x,z),out var bin))continue;
            foreach(var j in bin)
            {
                var w=ways[j];
                float value=w.cost+Vector3.Distance(p,w.at);
                if(value>=cost||!CanWalk(p,w.at))continue;
                best=j;cost=value;
            }
        }
        if(best<0)return null;
        var raw=new List<Vector3>();
        for(int j=best;j!=-1;j=ways[j].next)raw.Add(ways[j].at);
        raw.Add(target);
        for(int i=0;i<raw.Count;)
        {
            int last=Mathf.Min(i+5,raw.Count-1);
            while(last>i&&!CanWalk(p,raw[last]))last--;
            p=raw[last];i=last+1;
            if((line[line.Count-1]-p).sqrMagnitude>.0025f)line.Add(p);
        }
        return line.ToArray();
    }
    float LocateTurn()
    {
        float best=float.PositiveInfinity;
        float tail=0;
        for(int i=itinerary.Length-1;i>0;i--)
        {
            var a=itinerary[i-1];var b=itinerary[i];var d=b-a;
            float t=Mathf.Clamp01(Vector3.Dot(here-a,d)/Mathf.Max(.00001f,d.sqrMagnitude));
            var q=a+d*t;
            var diff=q-here;
            float off=diff.sqrMagnitude+4*diff.y*diff.y;
            if(off<best)
            {
                best=off;int next=i;
                while(next<itinerary.Length-1&&Gap(here,itinerary[next])<1.05f)next++;
                instruction=itinerary[next];remaining=tail+Vector3.Distance(here,b);
            }
            tail+=d.magnitude;
        }
        return best;
    }
    Vector3 Destination(int key)
    {
        if(key<havens.Length)return Mooring(key);
        int objective=key-havens.Length;
        return objective==Seed?nook[2]:traces[objective];
    }
    // The granary gate is closed during baking. Only an unlocked objective
    // may extend the path through its physical opening.
    Vector3[] BackToStory(Vector3 origin,int objective)
    {
        if(objective==Seed&&!unlocked)return null;
        var line=RouteTo(origin,havens.Length+objective);
        if(line==null||objective!=Seed)return line;
        var through=new List<Vector3>(line){nook[3],traces[Seed]};
        return through.ToArray();
    }
    void GuideRoute()
    {
        bool main=guide==StoryGuide&&!delivered;
        if(!main&&guide!=LampGuide){itinerary=null;return;}
        int key=main?havens.Length+Goal:selectedLamp;
        if(tracked!=key||wasOpen!=unlocked)itinerary=null;
        // Preserve the authored route for a player already following it.
        // Solve a direct return only after leaving the route, including
        // moving to a different floor in the same horizontal position.
        if(main&&itinerary==null)
        {
            NextTurn(out var off);
            if(off<4.2f)return;
        }
        if(itinerary!=null&&LocateTurn()<5.76f)return;
        if(tracked==key&&wasOpen==unlocked&&noRoute&&(here-noRouteFrom).sqrMagnitude<.49f)return;
        var line=main?BackToStory(here,Goal):RouteTo(here,key);
        if(line==null||line.Length<2)
        {
            noRoute=true;noRouteFrom=here;itinerary=null;
            if(!main&&!testing)UpdateTrail(10+selectedLamp,havens[selectedLamp]);
            return;
        }
        noRoute=false;itinerary=line;LocateTurn();
        if(!testing)UpdateTrail(main?15:10+selectedLamp,itinerary);
    }
}
