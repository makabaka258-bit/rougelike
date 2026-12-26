using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Apollo.KiteCombat;

public sealed partial class KiteWalk
{
    bool continuity;
    static string OutputDir=>Path.GetDirectoryName(Application.dataPath);
    void SurveyMovement(Transform town)
    {
        var dump=new System.Text.StringBuilder();
        string X(Vector3 p)=>$"{p.x/Span:F3}\t{p.y:F3}\t{p.z/Span:F3}";
        foreach(var box in FindObjectsByType<BoxCollider>())
        {
            if(!box.enabled||box.gameObject.layer!=0||box.isTrigger)continue;
            var t=box.transform;
            var half=box.size*.5f;
            var p=t.TransformPoint(box.center+Vector3.up*half.y);
            dump.AppendLine($"{box.name}\t{t.parent?.name}\t{X(p)}\t{X(t.TransformVector(Vector3.right*half.x))}\t{X(t.TransformVector(Vector3.forward*half.z))}\t{box.bounds.min.y:F3}");
        }
        File.WriteAllText(Path.Combine(OutputDir,"Solids.tsv"),dump.ToString());
        dump.Clear();
        foreach(var hall in halls)dump.AppendLine($"{hall.title}\t{X(hall.entry)}\t{X(hall.at)}\t{X(hall.exit)}");
        File.WriteAllText(Path.Combine(OutputDir,"Interiors.tsv"),dump.ToString());
        dump.Clear();
        for(int x=-106;x<=74;x++)
        for(int z=-42;z<=84;z++)
        {
            Vector3 p=P(x,z);
            if(!Physics.Raycast(p+Vector3.up*2.5f, Vector3.down,out var h,5,CombatRoom.Walls))continue;
            if(!Floor(h.point,out var q)||Physics.CheckSphere(q+Vector3.up*.8f,.45f,CombatRoom.Walls))continue;
            int exits=0;
            for(int a=0;a<8;a++)
            {
                var v=Quaternion.Euler(0,45*a,0)*Vector3.forward;
                if(Physics.SphereCast(q+Vector3.up*.84f,.45f,v,out _,3.45f,CombatRoom.Walls))continue;
                if(Floor(q+v*3.45f,out _)&&Floor(q+v*1.73f,out _))exits++;
            }
            dump.AppendLine($"{x}\t{z}\t{q.y:F3}\t{exits}");
        }
        File.WriteAllText(Path.Combine(OutputDir,"Open.tsv"),dump.ToString());
    }

    void CheckContinuity()
    {
        var root=FindAnyObjectByType<EmberMarket>().transform;
        guide=0;SurveyMovement(root);
        var list=root.GetComponentsInChildren<MeshRenderer>();
        var masks=new bool[list.Length];
        var boxes=new Bounds[list.Length];
        for(int m=0;m<list.Length;m++)boxes[m]=list[m].bounds;
        var seen=new int[list.Length];
        var cases=new List<Vector3[]>{west,high,strand,stair,bypass,quay,low,chime,ledge,north,reach,inner,outer,loop};
        foreach(var hall in halls)cases.Add(new[]{hall.entry,hall.at,hall.exit,hall.at,hall.entry});
        Latch(true);cases.Add(nook);cases.AddRange(havens);
        using var changes=new StreamWriter(Path.Combine(OutputDir,"Switches.tsv"));
        int serial=0,events=0,rapid=0,peak=0,frames=0;
        for(int index=0;index<cases.Count;index++)
        {
            var path=cases[index];
            Array.Clear(seen,0,seen.Length);
            snapView=true;
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];
                int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.28f);
                for(int j=0;j<n;j++)
                {
                    var p=Vector3.Lerp(a,b,j/(float)n);
                    if(Floor(p,out var floor))p=floor;
                    Place(p);Follow();
                    int count=0;
                    for(int m=0;m<list.Length;m++)
                    {
                        var r=list[m];
                        bool show=r.enabled&&!r.forceRenderingOff;
                        if(masks[m]==show)continue;
                        masks[m]=show;
                        if(i==1&&j==0)continue;
                        var bnd=boxes[m];
                        var v=cam.WorldToViewportPoint(bnd.center);
                        float radius=bnd.extents.magnitude/(cam.orthographicSize*2);
                        if(v.x< -radius/cam.aspect||v.x>1+radius/cam.aspect||v.y< -radius||v.y>1+radius||v.z<0)continue;
                        int gap=seen[m]==0?-1:serial-seen[m];
                        if(gap>0&&gap<17)rapid++;
                        seen[m]=serial;
                        changes.WriteLine($"{serial}\t{index}\t{SurveyPoint.x:F2}\t{here.y:F2}\t{SurveyPoint.z:F2}\t{m}\t{(show?1:0)}\t{gap}\t{r.name}\t{r.transform.parent?.name}\t{bnd.center.x/Span:F2}\t{bnd.center.y:F2}\t{bnd.center.z/Span:F2}\t{bnd.size.sqrMagnitude:F1}");
                        count++;
                    }
                    if(count>0)frames++;
                    events+=count;
                    peak=Mathf.Max(peak,count);
                    serial++;
                }
            }
        }
        Debug.Log($"SUMMARY stability {serial} steps; switched frames {frames}; renderer changes {events}; within .8s {rapid}; peak {peak}");
        Require(rapid==0&&frames<=5,"unexpected facade transitions");
        foreach(bool highFloor in new[]{false,true})
        {
            snapView=true;Place(P(-55,13,highFloor?3:0));Follow();
            for(int i=0;i<180;i++)
            {
                Place(P(-55,13,1.38f+Mathf.Sin(i*.42f)*.45f));
                Follow();
                Require(roofReached==highFloor&&overpass.Inside!=highFloor,"deck jitter");
            }
        }
        Debug.Log("PASS B21 stability, 360 threshold probes");
    }
}
