using UnityEngine;
using Apollo.KiteCombat;

public sealed partial class KiteWalk
{
    bool help;
    readonly Color ink = new Color32(7,24,33,224);
    readonly Color blood = new Color32(240,101,72,255);
    string Region()
    {
        var p=SurveyPoint;
        if(p.x> -47.6f&&p.x< -41&&p.z>27.1f&&p.z<33&&p.y<1)return "余火密窖";
        if(p.x>30&&p.x<70&&p.z>34&&p.z<57)return here.y>3?"听铜阁":"钟匠街";
        if(p.x>-52.4f&&p.x<38&&p.z>=8&&p.z<54)
        {
            if(p.x<-35&&p.y<3.5f)return "盐饼坊";
            if(p.y<.6f)return "阶下水道";
            if(p.z>=36&&Mathf.Abs(p.x)<6)return "白芷医舍";
            if(p.x<-7&&p.x>-22&&p.z>24)return "空秤庭";
            if(p.z<24&&p.x>=-17&&p.x<-11)return "空秤长阶";
            return "余火天街";
        }
        if(p.x>=-91&&p.x<-47&&p.z>6&&p.z<35)return p.y<.48f?"灯市下街":p.y<3.35f?"踏骨阶":p.y>5.63f?"引星灯台":"绛帆屋脊";
        int zone=0;
        for(int j=1;j<districts.Length;j++)if(Gap(here,districts[j])<Gap(here,districts[zone]))zone=j;
        return names[zone];
    }
    Vector2 ScreenPoint(Vector3 p)
    {
        var v=cam.WorldToScreenPoint(p);
        return new Vector2(v.x,Screen.height-v.y)/AtlasUnit;
    }
    void KeepClear(ref Vector2 v,float radius,float halfHeight)
    {
        // Reserve the player and the weapon head even at maximum zoom.
        var head=ScreenPoint(here+Vector3.up*2.32f);
        if(Mathf.Abs(v.x-head.x)<radius+32&&v.y>head.y-12-halfHeight&&v.y<head.y+130+halfHeight)
            v.y=head.y-halfHeight-18;
    }
    void Marker(Vector3 p,string label,Color tint)
    {
        var v=ScreenPoint(p+Vector3.up*2.05f);
        KeepClear(ref v,label==null?14:label.Length*8+15,label==null?10:17);
        if(v.y<70 || v.y>AtlasH-66 || v.x<16 || v.x>AtlasW-16)return;
        if(label==null){AtlasGem(v,10,ink);AtlasGem(v,6,tint);AtlasGem(v,3,AtlasPaper);}
        else
        {
            float w=label.Length*16+24;
            v.x=Mathf.Clamp(v.x,16+w/2,AtlasW-16-w/2);
            AtlasFill(new Rect(v.x-w/2,v.y-15,w,30),ink);
            AtlasText(new Rect(v.x-w/2,v.y-15,w,30),label,tint,16,true);
        }
    }
    void DrawOverlay()
    {
        if(map){DrawAtlas();return;}
        var a=room.Player;
        AtlasUnit=Mathf.Min(Screen.height/720f,Screen.width/1024f);
        float w=Screen.width/AtlasUnit,h=Screen.height/AtlasUnit;
        AtlasW=w;AtlasH=h;
        paper=AtlasMatrix=Matrix4x4.Scale(new Vector3(AtlasUnit,AtlasUnit,1));
        if(portrait){PortraitInfo(w,h);return;}
        int live=Count(true);
        if(survey<.35f)
        {
            if(live>0&&!delivered&&atMark==Goal&&(Goal!=Bell||RingReady))Marker(traces[Goal],"E   "+relics[Goal],AtlasGold);
            if(live==0)
            {
                for(int j=0;j<traces.Length;j++)if((!Found(j)||j==atMark&&until<=0||!delivered&&Goal==j)&&Mathf.Abs(here.y-traces[j].y)<1.5f&&Gap(here,traces[j])<10)
                    Marker(traces[j],j==atMark?(!delivered&&Goal==Bell&&j==Bell?(RingReady?"E   敲钟":"击退守钟人"):"E   "+relics[j]):null,AtlasGold);
                for(int j=0;j<halls.Length;j++)if((!read[j]||j==near&&until<=0)&&Mathf.Abs(here.y-halls[j].at.y)<1.5f&&Gap(here,halls[j].at)<10)
                    Marker(halls[j].at,j==near?"E   "+(read[j]?"重读":"拾取"):null,AtlasGreen);
            }
            for(int i=0;i<posts.Length;i++)
            {
                var e=room.Enemies[i];
                if(delay[i]>0&&e.Life>0)Marker(posts[i],"！",blood);
                if(!e.Targetable)continue;
                var v=ScreenPoint(e.transform.position+Vector3.up*2.4f);
                KeepClear(ref v,25,5);
                AtlasFill(new Rect(v.x-25,v.y-3,50,6),ink);
                AtlasFill(new Rect(v.x-24,v.y-2,48*Mathf.Clamp01(e.Life/(float)maxHealth[i]),4),e.WindingUp?AtlasGold:blood);
                if(e.WindingUp)AtlasText(new Rect(v.x-17,v.y-32,34,26),"！",blood,24,true);
            }
        }
        string weapon=a.Equipped==Weapon.Crescent?(a.Transformed?"日弓":"月镰"):(a.Transformed?"弦琴":"双刃");
        AtlasFill(new Rect(22,20,260,72),ink);
        AtlasFill(new Rect(22,20,3,72),AtlasGold);
        AtlasText(new Rect(39,25,130,26),weapon+"    /    "+a.Life,AtlasWhite,16);
        for(int i=0;i<2;i++)AtlasGem(new Vector2(235+i*22,38),8,a.Charges>i?AtlasGreen:AtlasRule);
        AtlasFill(new Rect(39,54,226,6),AtlasRule);
        AtlasFill(new Rect(39,54,226*Mathf.Clamp01(a.Life*.01f),6),blood);
        string buff=a.BuffTime>0?(a.Buff==Blessing.Guard?"守御":a.Buff==Blessing.Might?"强攻":"急奏")+" "+Mathf.CeilToInt(a.BuffTime)+"s":a.BuffCooldown>0?"冷却 "+Mathf.CeilToInt(a.BuffCooldown)+"s":"F  祈愿";
        AtlasText(new Rect(39,62,224,26),buff+"    × "+bank+"        余敌  "+Count(false),AtlasPale,14);
        AtlasFill(new Rect(w-236,20,214,72),ink);
        AtlasText(new Rect(w-222,24,186,30),Region(),AtlasWhite,18,true);
        AtlasText(new Rect(w-225,53,192,31),"G  "+AtlasGuides[guide]+"     M  地图",AtlasColors[guide],14,true);
        if(survey<.35f)ShorePrompts(w,h,live);
        if(guide!=LampGuide)StoryBar(w,h,live);
        if(ending||paused||a.Life<=0)PassagePanel(w,h);
        else if(help)
        {
            AtlasFill(new Rect(22,h-184,318,164),ink);
            AtlasText(new Rect(40,h-176,288,148),"WASD  移动       空格  闪避\n左键 / 右键  攻击      Q  变形\nTab  换武器       E  互动      F  祈愿\nV  远眺   ＋ / －  视距    C  人物\nR  重来       Esc  暂停      H  收起",AtlasWhite,16);
        }
        else if(a.Life==0||until>0||Count(false)==0)
        {
            string message=note==ArrivalTip&&guide!=StoryGuide ? (guide==LampGuide?"跟随紫色路标前往渡口。   M  选择引航灯    E  点灯    F  祈愿":"WASD  移动    E  调查    G  引路    M  地图    H  按键") : note;
            string text=a.Life==0?"潮水合拢      /      R  重新出发":until>0?message:"守卫已清，街巷可自由探索。";
            float width=Mathf.Min(776,Mathf.Max(318,text.Length*17+50));
            var panel=new Rect((w-width)/2,h-(text.Length>48?104:72),width,text.Length>48?80:48);
            AtlasFill(panel,ink);
            wrapping=true;
            AtlasText(new Rect(panel.x+17,panel.y,width-34,panel.height),text,AtlasWhite,16,true);
            wrapping=false;
        }

    }
    int[] maxHealth;
}
