using System;
using System.Collections.Generic;
using UnityEngine;
using Apollo.KiteCombat;

// Local story for the standalone B trial. Only reads combat outcomes.
// Nothing here writes the main campaign's saves or grants persistent power.
public sealed partial class KiteWalk
{
    const int StoryGuide=4;
    const int Tollkeeper=19;
    const int Flour=7,Ledger=8,Seed=9,Bell=5;
    readonly Vector3[][] journey=new Vector3[5][];
    bool delivered,ending,paused;
    float passage;
    int sealedMarks,defeated;
    bool Found(int index)=>(kept&(1<<index))!=0;
    int Chapter=>!Found(Flour)?(Found(Ledger)?2:0):!Found(Ledger)?1:!Found(Seed)?3:4;
    int Goal=>Chapter switch{0 or 2=>Flour,1=>Ledger,3=>Seed,_=>Bell};
    bool RingReady=>room.Enemies[Tollkeeper].Life==0;
    int NextGuide=>guide==0&&!delivered?StoryGuide:guide==StoryGuide||guide==0?boats<5?LampGuide:1:guide==LampGuide?1:(guide+1)%4;
    string Objective=>delivered?"自由探索":Chapter switch
    {
        0=>"沿下街进盐饼坊，寻找炉印",
        1=>"去隔壁账房，翻开盐粮账",
        2=>"回到烘炉旁，拾取另半枚印",
        3=>"穿过炉后的铜门，取走麦种",
        _=>RingReady?"到听铜阁敲钟，放行渡船":"登上天街，击退听铜阁守卫"
    };
    string StoryName=>delivered?"归航":"最后一船";
    string PassageTime=>$"{(int)passage/60:00}′{(int)passage%60:00}″";
    void BindJourney()
    {
        var route=new List<Vector3>();
        void Link(Vector3[] path,int a,int b)
        {
            for(int i=a;;i+=Math.Sign(b-a))
            {
                if(route.Count==0||(route[route.Count-1]-path[i]).sqrMagnitude>.0025f)route.Add(path[i]);
                if(i==b)break;
            }
        }
        route.Add(start);
        Link(west,3,west.Length-1);Link(low,0,5);Link(quay,0,2);
        route.Add(traces[Flour]);
        journey[0]=route.ToArray();
        journey[1]=new[]{traces[Flour],quay[3],traces[Ledger]};
        journey[2]=new[]{traces[Ledger],quay[3],traces[Flour]};
        route.Clear();
        route.Add(traces[Ledger]);Link(nook,0,nook.Length-1);
        journey[3]=route.ToArray();
        route.Clear();
        Link(nook,nook.Length-1,1);Link(quay,2,0);Link(low,5,8);
        Link(high,14,12);Link(strand,2,strand.Length-1);
        journey[4]=route.ToArray();
    }
    const string ArrivalTip="沿琥珀色路标去盐饼坊。   WASD  移动    E  调查    C  人物    H  按键";
    void StartPassage()
    {
        ResetHavens();
        delivered=ending=paused=help=false;
        passage=0;defeated=sealedMarks=0;
        guide=StoryGuide;
        Say(ArrivalTip,10);
    }
    void Toll(int index)
    {
        if(delivered||index!=Bell||!Found(Seed))return;
        if(!RingReady){Say("守钟人拦住了铜索。击退他，再按 E 敲钟。",4);return;}
        sealedMarks=Marks;defeated=posts.Length-Count(false);
        delivered=ending=true;
        if(guide==StoryGuide)guide=0;
        until=0;
    }
    // Locate the nearest point of the active itinerary in three dimensions.
    // Upper landing and lower passage share XZ coordinates. Avoid switching
    // floors when the player stops in the shadow of a staircase.
    Vector3 NextTurn(out float off)
    {
        Vector3[] path=journey[Chapter];
        var closest=path[0];int section=0;
        float best=float.PositiveInfinity;
        for(int i=1;i<path.Length;i++)
        {
            var v=path[i]-path[i-1];
            var t=Mathf.Clamp01(Vector3.Dot(here-path[i-1],v)/Mathf.Max(v.sqrMagnitude,.0001f));
            var q=path[i-1]+v*t;var d=q-here;
            float metric=d.sqrMagnitude+3*d.y*d.y;
            if(metric<best){best=metric;closest=q;section=i;}
        }
        off=Mathf.Sqrt(best);
        if(off>3.6f)return closest;
        float left=6;
        for(int i=section;i<path.Length;i++)
        {
            float d=Vector3.Distance(closest,path[i]);
            if(d>left)return Vector3.MoveTowards(closest,path[i],left);
            closest=path[i];left-=d;
        }
        return closest;
    }
    void StoryBar(float w,float h,int live)
    {
        if(survey>.3f||delivered)return;
        var x=w*.5f;
        float width=Mathf.Min(398,w-604);
        AtlasFill(new Rect(x-width/2,20,width,62),ink);
        int stage=Chapter switch { 0=>0, 1 or 2=>1, 3=>2, _=>3 };
        for(int i=0;i<4;i++)
            AtlasFill(new Rect(x-width*.5f+i*(width+3)*.25f,20,(width-9)*.25f,2),i<stage?AtlasGreen:i==stage?AtlasGold:AtlasRule);
        AtlasText(new Rect(x-width/2,23,width,23),StoryName+"      /      "+(stage+1)+"  ·  4",AtlasGold,14,true);
        AtlasText(new Rect(x-width/2,44,width,32),Objective,AtlasWhite,17,true);
        if(guide!=StoryGuide||live>0||atMark==Goal)return;
        var next=NextTurn(out float off);
        // Keep the route aid out of the character's silhouette.
        if(itinerary!=null)
        {
            if(Gap(here,traces[Goal])<7&&Mathf.Abs(here.y-traces[Goal].y)<1.2f)return;
            next=instruction;off=remaining;
        }
        else if(off<4.2f)return;
        var v=ScreenPoint(next)-new Vector2(x,h*.5f);
        var norm=v.normalized;
        var p=new Vector2(x,h*.5f)+norm*Mathf.Min((w*.5f-94)/Mathf.Max(.001f,Mathf.Abs(norm.x)),
            (h*.5f-142)/Mathf.Max(.001f,Mathf.Abs(norm.y)));
        var side=new Vector2(-norm.y,norm.x);
        AtlasFill(new Rect(p.x-54,p.y-16,108,32),ink);
        AtlasText(new Rect(p.x-54,p.y-16,108,32),itinerary!=null?Mathf.CeilToInt(off)+" 米":"返回引路  "+Mathf.CeilToInt(off),AtlasGold,14,true);
        var tip=p+norm*(29+43*Mathf.Abs(norm.x));
        AtlasStroke(tip,tip-norm*11+side*8,AtlasGold,3);
        AtlasStroke(tip,tip-norm*11-side*8,AtlasGold,3);
    }
    void PassagePanel(float w,float h)
    {
        float x=w/2,y=h/2;
        bool fallen=room.Player.Life<=0;
        AtlasFill(new Rect(0,0,w,h),new Color32(6,16,24,140));
        AtlasFill(new Rect(x-295,y-153,590,306),new Color32(9,29,38,246));
        AtlasFill(new Rect(x-295,y-153,590,3),AtlasGold);
        void Row(float at,string s,int size,Color tone,float height=32)=>AtlasText(new Rect(x-283,y+at,566,height),s,tone,size,true);
        Row(-131,"波 塞 冬 章    /    余 火 天 街",15,AtlasGold);
        Row(-96,ending?"两声钟响，渡船离岸":fallen?"潮水合拢":"歇脚",30,AtlasWhite,51);
        if(ending)
        {
            Row(-33,boats==0?"第一声收绳，第二声放船。四十袋麦种随最后一船出海了。":boats==5?"五处引航灯全部亮起。五艘渡船护送最后一船麦种出海。":"四十袋麦种运出海湾。另有 "+boats+" 艘渡船循着灯火平安离岸。",16,AtlasWhite);
            Row(6,"用时  "+PassageTime+"      旧记  "+sealedMarks+" / 14      击退  "+defeated+" / "+posts.Length,16,AtlasGreen);
        }
        else
        {
            Row(-33,fallen?"城里还有人守着灯，等你再回来。":Objective,17,AtlasWhite);
            Row(6,"行程  "+PassageTime+"      旧记  "+Marks+" / 14      击退  "+(posts.Length-Count(false))+" / "+posts.Length,16,AtlasGreen);
        }
        AtlasFill(new Rect(x-252,y+59,504,1),AtlasRule);
        Row(78,ending?"回车   留在街上      ·      R   新一局      ·      Esc   退出":fallen?"R   重新出发      ·      Esc   退出":"Esc   继续      ·      R   重新出发      ·      回车   退出游戏",16,AtlasGold,44);
    }
}
