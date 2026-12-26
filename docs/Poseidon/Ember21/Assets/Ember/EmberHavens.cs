using System;
using System.Collections.Generic;
using UnityEngine;
using Apollo.KiteCombat;

// Optional ground-level diversions. A post guards a harbour signal, never a
// main-story key. The indices refer to the added sentries at the end of posts.
public sealed partial class KiteWalk
{
    const int LampGuide=5;
    readonly int[] lampKeepers={22,23,25,26,28};
    readonly string[] moorings={"网匠渡","盐牢暗渠","东堤船坞","回流井","退水空坛"};
    readonly string[] arrivals={
        "网匠把渔网拧成缆绳，拖出了搁浅的渡船。",
        "送餐人沿着亮起的水渠，把囚船带出暗闸。",
        "船坞传来三下槌响。最后一根桨修好了。",
        "井下的孩子认出了信号。小船正绕过暗礁。",
        "守灯人解下祭坛的红绸，给旧驳船缝了一面帆。"};
    readonly Vector3[][] havens={
        new[]{P(-72,-7),P(-72,-14),P(-71,-15),P(-71,-16),P(-67,-20),P(-67,-21),P(-68,-22),P(-68,-25)},
        new[]{P(0,-6,-.75f),P(-9,-15,-.75f),P(-10,-15,-.75f),P(-11,-16,-.75f),P(-12,-16,-.75f),P(-14,-18,-.75f),
            P(-14,-21,-.75f),P(-15,-22,-.75f),P(-20,-22,-.75f),P(-19,-23,-.75f),P(-16,-23,-.75f)},
        new[]{P(39,22),P(42,19),P(61,19),P(63,19),P(64,18)},
        new[]{P(0,48),P(-2,46),P(-5,46),P(-8,46)},
        new[]{P(-75,45,-.75f),P(-76,46,-.75f),P(-80,46,-.75f),P(-87,53,-.75f),P(-87,62,-.75f),P(-88,63,-.75f),
            P(-89,63,-.75f),P(-90,64,-.75f)}
    };
    int lights,boats,selectedLamp=-1,nearLamp=-1;
    readonly Renderer[] lanterns=new Renderer[5];
    static readonly Color FerryInk=new Color32(208,174,255,255);
    Vector3 Mooring(int i)=>havens[i][havens[i].Length-1];
    bool Burning(int i)=>(lights&(1<<i))!=0;
    bool SafeHarbour(int i)=>room.Enemies[lampKeepers[i]].Life==0;
    Vector3 FireAt(int i)=>Mooring(i)+Vector3.up*.71f;
    int ClosestHaven()
    {
        float nearest=float.MaxValue;int index=-1;
        for(int i=0;i<havens.Length;i++)
        {
            if(Burning(i))continue;
            float gap=Gap(here,Mooring(i));
            if(gap<nearest){nearest=gap;index=i;}
        }
        return index;
    }
    void PickGuide(int i)
    {
        guide=i;itinerary=null;
        if(i!=LampGuide)return;
        selectedLamp=ClosestHaven();
        if(selectedLamp<0)guide=delivered?0:StoryGuide;
    }
    void ResetHavens()
    {
        if(!testing)for(int j=0;j<havens.Length;j++)
        {
            if(Burning(j))sunlight.RemoveLamp(FireAt(j));
            if(lanterns[j])lanterns[j].enabled=false;
        }
        tracked=-1;itinerary=null;
        nearLamp=selectedLamp=-1;lights=boats=0;
    }
    void Signal(bool interact)
    {
        nearLamp=-1;
        for(int i=0;i<havens.Length;i++)
        {
            if(Burning(i))continue;
            var point=Mooring(i);
            if(Gap(here,point)>2.08f||Mathf.Abs(here.y-point.y)>.45f||room.Blocked(here,point-here))continue;
            nearLamp=i;
            if(!interact)return;
            if(!SafeHarbour(i)){Say("守卫还握着引火石。先击退这处灯台的守卫。",3);return;}
            lights|=1<<i;boats++;bank++;
            if(!testing){lanterns[i].enabled=true;sunlight.AddLamp(FireAt(i));}
            Say(moorings[i]+"    "+arrivals[i]+"    祈愿 +1",6);
            nearLamp=-1;
            if(guide==LampGuide&&selectedLamp==i)PickGuide(LampGuide);
            return;
        }
    }
    void BuildSignals(Transform town)
    {
        for(int i=0;i<havens.Length;i++)
        {
            Renderer Mount(EmberChisel work,string name)
            {
                var shape=work.Bake(name);craftMeshes.Add(shape);
                var t=new GameObject(name).transform;
                t.SetParent(town,false);
                t.position=Mooring(i);
                t.localScale=new Vector3(1/Span,.625f,1/Span);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=shape;
                var r=t.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial=ceramic;
                return r;
            }
            // A low brazier set into a tiled compass. The outer ring is flush
            // with the paving so that the full circle remains traversable.
            var stone=new EmberChisel();
            var id=Quaternion.identity;
            stone.Lathe(Vector3.zero,id,12,BlueBlack,new(1.61f,-.077f,1.61f),new(1.58f,.081f,1.58f));
            stone.Rod(Vector3.up*.082f,Vector3.up*.105f,1.28f,1.28f,Teal,12);
            for(int j=0;j<12;j++)
            {
                var rot=Quaternion.Euler(0,j*30+i*8,0);
                stone.Box(rot*A(0,.1f,1.395f),A(.57f,.045f,.133f),j%3==0?Honey:Reeds,rot);
                stone.Leaf(rot*A(0,.122f,.544f),rot*A(0,.122f,1.185f),rot*A(.17f,0,0),Vector3.up*.036f,
                    j%2==0?0x624885:0x9075B9,j%3==0?Linen:0xB092CE);
            }
            stone.Lathe(Vector3.zero,id,10,Chestnut,new(.53f,.114f,.53f),new(.37f,.211f,.37f),new(.63f,.383f,.63f));
            stone.Rod(Vector3.up*.371f,Vector3.up*.437f,.654f,.64f,Honey,10);
            stone.Rod(Vector3.up*.438f,Vector3.up*.445f,.56f,.56f,BlueBlack,10);
            for(int j=0;j<5;j++)
            {
                var rot=Quaternion.Euler(0,72*j,0);
                stone.Rod(rot*A(.36f,.454f,-.136f),rot*A(-.063f,.586f,.142f),.069f,.049f,Cord,6);
            }
            Mount(stone,"Harbour · "+moorings[i]);
            var fire=new EmberChisel();
            for(int j=0;j<9;j++)
            {
                var rot=Quaternion.Euler(0,j*40,0);
                fire.Rod(rot*A(.305f,.48f,0),rot*A(.169f,.89f+.27f*Mathf.Cos(j*2.86f),.063f),.142f,.006f,LiveCoals,5);
            }
            fire.Rod(Vector3.up*.45f,A(.065f,1.623f,.068f),.223f,.013f,LiveCoals);
            lanterns[i]=Mount(fire,"Beacon · "+moorings[i]);
            lanterns[i].enabled=false;
        }
    }
    void HarbourPins(ref float nearest)
    {
        if(AtlasFloor==2)return;
        for(int i=0;i<havens.Length;i++)
        {
            var p=AtlasPoint(Mooring(i));
            if(p.x<AtlasBar+6||p.x>AtlasW-6||p.y<47||p.y>AtlasH-44)continue;
            var colour=Burning(i)?AtlasGold:FerryInk;
            bool chosen=guide==LampGuide&&selectedLamp==i;
            AtlasReserved.Add(new Rect(p.x-11,p.y-13,22,26));
            AtlasGem(p,chosen?14:11,AtlasPaper);
            AtlasGem(p,chosen?10:7,colour);
            AtlasFill(new Rect(p.x-4,p.y+4,8,2),AtlasPaper);
            float gap=(AtlasMouse-p).magnitude;
            if(gap<nearest&&AtlasMouse.x>AtlasBar)
            {
                nearest=gap;AtlasHint=moorings[i]+"    /    "+(Burning(i)?"渡船已离港":"左键追踪引航灯，击退守卫后按 E 点燃");
            }
        }
    }
    bool SelectHaven()
    {
        if(AtlasFloor==2||AtlasMouse.x<AtlasBar+8||AtlasMouse.y<43||AtlasMouse.y>AtlasH-43)return false;
        for(int i=0;i<havens.Length;i++)
        {
            if(Burning(i)||(AtlasPoint(Mooring(i))-AtlasMouse).sqrMagnitude>196)continue;
            guide=LampGuide;selectedLamp=i;itinerary=null;
            return true;
        }
        return false;
    }
    void ShorePrompts(float w,float h,int live)
    {
        for(int i=0;i<havens.Length;i++)
        {
            if(Burning(i)||Mathf.Abs(here.y-Mooring(i).y)>1.44f||Gap(here,Mooring(i))>13)continue;
            string prompt=nearLamp==i?(SafeHarbour(i)?"E   点亮"+moorings[i]:"击退守灯人"):null;
            if(prompt==null&&live==0&&Gap(here,Mooring(i))<8)prompt=moorings[i]+" · 引航灯";
            if(prompt!=null||live==0)Marker(Mooring(i),prompt,FerryInk);
        }
        if(guide!=LampGuide||selectedLamp<0)return;
        var current=Mooring(selectedLamp);
        float width=Mathf.Min(398,w-604);float x=w*.5f;
        AtlasFill(new Rect(x-width/2,20,width,62),ink);
        AtlasFill(new Rect(x-width/2,20,width,2),FerryInk);
        AtlasText(new Rect(x-width/2,23,width,23),"支线   /   五渡引航      "+boats+"  ·  5",FerryInk,14,true);
        AtlasText(new Rect(x-width/2,44,width,32),moorings[selectedLamp]+"      "+(SafeHarbour(selectedLamp)?"点亮引航灯":"击退守灯人"),AtlasWhite,17,true);
        if((ScreenPoint(current)-new Vector2(x,h*.5f)).magnitude<200||live>0||help||itinerary==null)return;
        var direction=ScreenPoint(instruction)-ScreenPoint(here);
        if(direction.sqrMagnitude<1)return;
        var axis=direction.normalized;
        var point=new Vector2(x,h*.5f)+axis*Mathf.Min((x-86)/Mathf.Max(.001f,Mathf.Abs(axis.x)),
            (h*.5f-139)/Mathf.Max(.001f,Mathf.Abs(axis.y)));
        var side=new Vector2(-axis.y,axis.x);
        var tip=point+axis*(27+28*Mathf.Abs(axis.x));
        AtlasFill(new Rect(point.x-43,point.y-14,86,28),ink);
        AtlasText(new Rect(point.x-43,point.y-14,86,28),Mathf.RoundToInt(remaining)+" 米",FerryInk,15,true);
        AtlasStroke(tip,tip-axis*11+side*8,FerryInk,3);
        AtlasStroke(tip,tip-axis*11-side*8,FerryInk,3);
    }
}
