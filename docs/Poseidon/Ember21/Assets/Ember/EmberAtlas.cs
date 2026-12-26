using UnityEngine;
using System.Collections.Generic;

// A plan of the playable district, derived from the same floor colliders and
// traversal polylines as the character. No secondary camera or duplicate scene.
public sealed partial class KiteWalk
{
    static readonly Color AtlasPaper = new Color32(7,27,34,255), AtlasSide = new Color32(9,34,40,255),
        AtlasGold = new Color32(243,188,104,255), AtlasGreen = new Color32(103,222,193,255),
        AtlasWhite = new Color32(248,239,216,255), AtlasPale = new Color32(157,192,187,255),
        AtlasRule = new Color32(61,90,91,255), AtlasBlue = new Color32(129,180,189,255);
    static readonly string[] AtlasLevels = { "全城", "街巷", "屋脊" };
    static readonly string[] AtlasGuides = { "隐藏引路", "天街与长阶", "作坊与飞檐", "灯台与医舍", "最后一船", "五渡引航" };
    static readonly Color[] AtlasColors = { AtlasBlue, AtlasGold, AtlasGreen, AtlasWhite, AtlasGold, new Color32(208,174,255,255) };
    readonly List<Rect> AtlasReserved = new(56);
    readonly List<Vector2> AtlasStreetPoints = new(1400);
    string AtlasHint;
    readonly Texture2D[] AtlasSheets = new Texture2D[3];
    byte[] AtlasTerrain;
    Vector2 AtlasRight, AtlasDown, AtlasCentre, AtlasMouse, AtlasPan, AtlasLast;
    Matrix4x4 AtlasMatrix;
    int AtlasFloor, AtlasFrame = -20;
    float AtlasZoom = 1, AtlasScale, AtlasW, AtlasH, AtlasUnit;
    bool AtlasDragging;
    const float AtlasBar = 240, AtlasPitch = .67f;
    const int AtlasSize = 1024;

    Vector2 AtlasLocal(Vector3 p)
    {
        // Chart units retain the original scale. Actor, route and mesh positions
        // have all undergone the same horizontal expansion in the playable build.
        Vector2 v = new(p.x/Span,p.z/Span);
        return new Vector2(Vector2.Dot(v,AtlasRight), Vector2.Dot(v,AtlasDown)*AtlasPitch);
    }
    Vector2 AtlasPoint(Vector3 p) => AtlasCentre + AtlasPan + AtlasScale*(AtlasLocal(p)-new Vector2(5,-28));
    void AtlasLayout()
    {
        var t = cam.transform;
        AtlasRight = new Vector2(t.right.x,t.right.z).normalized;
        AtlasDown = new Vector2(-t.forward.x,-t.forward.z).normalized;
        AtlasUnit = Mathf.Max(.01f,Mathf.Min(Screen.height/720f,Screen.width/1000f));
        AtlasW = Screen.width/AtlasUnit; AtlasH = Screen.height/AtlasUnit;
        AtlasCentre = new Vector2((AtlasBar+AtlasW)*.5f,AtlasH*.5f);
        AtlasScale = Mathf.Max(1,Mathf.Min((AtlasW-AtlasBar-72)/166f, (AtlasH-132)/118f))*AtlasZoom;
        AtlasMouse = new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/AtlasUnit;
    }

    // Rasterise rotated box tops once. Index in chart (top-down) order, then
    // invert rows for Unity's bottom-left texture origin. Hatch walls, not floors.
    void AtlasBake()
    {
        AtlasTerrain = new byte[AtlasSize*AtlasSize];
        foreach (var b in FindObjectsByType<BoxCollider>())
        {
            if (!b.enabled || b.isTrigger || b.gameObject.layer != 0) continue;
            var n = b.name;
            bool walk = n=="Walkable" || n=="Road" || n=="Towpath";
            var bounds = b.bounds;
            if (bounds.max.y< -2 || bounds.min.y>9 || (!walk && bounds.size.y<.65f)) continue;
            // Each height band owns two bits (floor and wall). A bridge must
            // not erase a lower alley just because their footprints overlap.
            byte ink = (byte)((walk?1:2) << (bounds.center.y>2 ? 2 : 0));
            var t = b.transform;
            Vector2 Uv(Vector3 p) => (AtlasLocal(p)-new Vector2(-123,-156))*4;
            Vector3 o = t.TransformPoint(b.center+Vector3.up*(b.size.y*.5f));
            var center = Uv(o);
            var dx = Uv(o+t.TransformVector(Vector3.right*(b.size.x*.5f)))-center;
            var dy = Uv(o+t.TransformVector(Vector3.forward*(b.size.z*.5f)))-center;
            float w = Mathf.Abs(dx.x)+Mathf.Abs(dy.x), h = Mathf.Abs(dx.y)+Mathf.Abs(dy.y);
            float area = Mathf.Abs(dx.x*dy.y-dx.y*dy.x);
            if (area<.08f || area>45000) continue;
            int y0 = Mathf.Max(0,Mathf.FloorToInt(center.y-h)), y1 = Mathf.Min(AtlasSize-1,Mathf.CeilToInt(center.y+h));
            int x0 = Mathf.Max(0,Mathf.FloorToInt(center.x-w)), x1 = Mathf.Min(AtlasSize-1,Mathf.CeilToInt(center.x+w));
            for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
            {
                float u=x+.5f-center.x, v=y+.5f-center.y;
                if(Mathf.Abs(u*dy.y-v*dy.x)>area || Mathf.Abs(v*dx.x-u*dx.y)>area) continue;
                int k=y*AtlasSize+x;
                AtlasTerrain[k]|=ink;
            }
        }
    }
    Texture2D AtlasLayer()
    {
        if(AtlasSheets[AtlasFloor])return AtlasSheets[AtlasFloor];
        if(AtlasTerrain==null)AtlasBake();
        var terrain=new byte[AtlasTerrain.Length];
        for(int i=0;i<terrain.Length;i++)
        {
            int bits=AtlasTerrain[i];
            int upper=bits>>2,lower=bits&3;
            bool roof=AtlasFloor==2 || (AtlasFloor==0 && upper!=0);
            int band=roof?upper:lower;
            terrain[i]=(byte)(band==0?0:band>1?3:roof?2:1);
        }
        Color32[] pixels = new Color32[terrain.Length];
        for(int y=6;y<AtlasSize-6;y++)for(int x=6;x<AtlasSize-6;x++)
        {
            int k=y*AtlasSize+x;
            byte value=terrain[k];
            bool Shore(int d)=>terrain[k-d]!=value || terrain[k+d]!=value ||
                terrain[k-d*AtlasSize]!=value || terrain[k+d*AtlasSize]!=value;
            Color32 tint;
            if(value==0)
            {
                if(Shore(2)) tint = new Color32(63,109,108,255);
                else if(Shore(5)) tint = new Color32(21,57,63,255);
                else continue;
            }
            else if(value==3)tint = (x+y)%6==0 ? new Color32(46,74,75,255) : new Color32(17,42,47,255);
            else if(Shore(1))tint = new Color32(74,108,104,255);
            else tint = value==2 ? new Color32(76,86,78,255) : new Color32(31,66,71,255);
            pixels[(AtlasSize-y-1)*AtlasSize+x]=tint;
        }
        Texture2D sheet=new Texture2D(AtlasSize,AtlasSize,TextureFormat.RGBA32,true)
            {name="余火天街 · 地形拓印",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        sheet.SetPixels32(pixels);
        sheet.Apply(true,true);
        return AtlasSheets[AtlasFloor]=sheet;
    }
    void OnDestroy() { if(inkPass)Destroy(inkPass);typesetter?.Invalidate();ReleaseInteriors();ReleaseTrails();foreach(var sheet in AtlasSheets)if(sheet)Destroy(sheet); }

    Rect AtlasLevelBox(int i) => new(20+i*67,149,64,35);
    Rect AtlasGuideBox(int i) => new(20,237+(i==0?5:i>=4?i-4:i+1)*29,200,28);
    Rect AtlasResetBox => new(20,AtlasH-111,200,36);
    Rect AtlasBackBox => new(20,AtlasH-64,200,42);
    void AtlasReset(){AtlasZoom=1;AtlasPan=Vector2.zero;AtlasDragging=false;}
    bool AtlasInput()
    {
        AtlasLayout();
        if(Time.frameCount-AtlasFrame>2){AtlasReset();AtlasFloor=0;}
        AtlasFrame=Time.frameCount;
        if(Input.GetKeyDown(KeyCode.Tab))AtlasFloor=(AtlasFloor+1)%3;
        if(Input.GetKeyDown(KeyCode.G))PickGuide(NextGuide);
        if(Input.GetKeyDown(KeyCode.Home))AtlasReset();
        if(Input.GetMouseButtonDown(0))
        {
            if(AtlasBackBox.Contains(AtlasMouse))return true;
            if(AtlasResetBox.Contains(AtlasMouse))AtlasReset();
            for(int i=0;i<3;i++)if(AtlasLevelBox(i).Contains(AtlasMouse))AtlasFloor=i;
            for(int i=0;i<6;i++)if(AtlasGuideBox(i).Contains(AtlasMouse)&&!(delivered&&i==StoryGuide))PickGuide(i);
            if(SelectHaven()){AtlasDragging=false;return true;}
            AtlasDragging=AtlasMouse.x>AtlasBar;
            AtlasLast=AtlasMouse;
        }
        if(guide==LampGuide||guide==StoryGuide)GuideRoute();
        if(!Input.GetMouseButton(0))AtlasDragging=false;
        if(AtlasDragging){AtlasPan+=AtlasMouse-AtlasLast;AtlasLast=AtlasMouse;}
        float wheel=Input.mouseScrollDelta.y;
        if(wheel!=0 && AtlasMouse.x>AtlasBar)
        {
            float zoom=Mathf.Clamp(AtlasZoom*Mathf.Pow(1.19f,wheel),1,5);
            AtlasPan+=(AtlasMouse-AtlasCentre-AtlasPan)*(1-zoom/AtlasZoom);
            AtlasZoom=zoom;
        }
        Vector2 limit=new Vector2((AtlasW-AtlasBar)*.5f,AtlasH*.5f)*(AtlasZoom-1);
        AtlasPan=Vector2.Min(limit,Vector2.Max(-limit,AtlasPan));
        return false;
    }

    void AtlasStroke(Vector2 p,Vector2 q,Color c,float width)
    {
        Vector2 d=q-p;
        paper=AtlasMatrix*Matrix4x4.TRS(p,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        AtlasFill(new Rect(-width*.37f,-width/2,d.magnitude+width*.74f,width),c);
        paper=AtlasMatrix;
    }
    void AtlasGem(Vector2 p,float r,Color c)
    {
        paper=AtlasMatrix*Matrix4x4.TRS(p,Quaternion.Euler(0,0,45),Vector3.one);
        AtlasFill(new Rect(-r*.71f,-r*.71f,r*1.42f,r*1.42f),c);
        paper=AtlasMatrix;
    }
    bool AtlasVisible(float y)=>AtlasFloor==0 || (AtlasFloor==2 ? y>=2 : y<2);
    void AtlasRoute(Vector3[] path,int id,bool casing)
    {
        bool selected=id==guide&&guide!=0;
        float width=selected?3.6f:id==0?1.6f:2.3f;
        Color ink=casing?AtlasPaper:AtlasColors[id];
        if(!casing && guide!=0&&!selected)ink=Color.Lerp(AtlasPaper,ink,id==0?.76f:.62f);
        for(int i=1;i<path.Length;i++)
        {
            if(!AtlasVisible(path[i-1].y)&&!AtlasVisible(path[i].y))continue;
            var p=AtlasPoint(path[i-1]); var q=AtlasPoint(path[i]);
            if(Mathf.Max(p.x,q.x)<AtlasBar || Mathf.Min(p.x,q.x)>AtlasW ||
               Mathf.Max(p.y,q.y)<0 || Mathf.Min(p.y,q.y)>AtlasH)continue;
            AtlasStroke(p,q,ink,width+(casing?3:0));
            if(casing)
            {
                int steps=Mathf.CeilToInt((q-p).magnitude/9);
                for(int k=0;k<steps;k++)AtlasStreetPoints.Add(Vector2.Lerp(p,q,k/(float)steps));
            }
        }
    }
    void AtlasRoutes(bool casing)
    {
        AtlasRoute(inner,0,casing);AtlasRoute(outer,0,casing);AtlasRoute(loop,0,casing);
        AtlasRoute(low,2,casing);AtlasRoute(north,2,casing);AtlasRoute(quay,2,casing);
        if(unlocked)AtlasRoute(nook,2,casing);
        AtlasRoute(west,1,casing);AtlasRoute(high,1,casing);AtlasRoute(strand,1,casing);
        AtlasRoute(stair,1,casing);AtlasRoute(chime,1,casing);AtlasRoute(ledge,2,casing);
        AtlasRoute(reach,3,casing);AtlasRoute(bypass,3,casing);
        for(int i=0;i<havens.Length;i++)if(guide!=LampGuide||selectedLamp==i)
            AtlasRoute(guide==LampGuide&&itinerary!=null?itinerary:havens[i],LampGuide,casing);
        if(guide==StoryGuide)AtlasRoute(itinerary??journey[Chapter],StoryGuide,casing);
    }
    void AtlasName(Vector2 p,string name,Color c,bool priority=false)
    {
        if(p.x<AtlasBar || p.x>AtlasW || p.y<42 || p.y>AtlasH-43)return;
        float w=18+name.Length*(priority?17:15);
        int minimum=int.MaxValue;
        Rect chosen=default;
        for(int i=0;i<8;i++)
        {
            float x=i<2?p.x-w*.5f:i%2==0?p.x+14:p.x-w-14;
            float y=i==0||i==4||i==5?p.y-41:i==1||i>=6?p.y+13:p.y-14;
            Rect box=new(x,y,w,28);
            if(x<AtlasBar+8 || x+w>AtlasW-8 || y<46 || y+28>AtlasH-45)continue;
            bool busy=false;
            foreach(Rect r in AtlasReserved)if(r.Overlaps(box)){busy=true;break;}
            if(busy)continue;
            int overlaps=0;
            foreach(Vector2 point in AtlasStreetPoints)if(box.Contains(point)&&++overlaps>=minimum)break;
            if(overlaps>=minimum)continue;
            minimum=overlaps;
            chosen=box;
            if(minimum==0)break;
        }
        if(minimum==int.MaxValue)return;
        AtlasReserved.Add(new Rect(chosen.x-3,chosen.y-3,w+6,34));
        AtlasFill(chosen,AtlasPaper);
        AtlasText(chosen,name,c,priority?17:15,true);
    }
    void AtlasMarks()
    {
        AtlasReserved.Clear();
        var hero=AtlasPoint(here);
        AtlasReserved.Add(new Rect(hero.x-13,hero.y-13,26,26));
        AtlasHint=null;
        float best=16;
        for(int i=0;i<halls.Length+traces.Length;i++)
        {
            int j=i-halls.Length;
            bool trace=j>=0;
            Vector3 at=trace?traces[j]:halls[i].at;
            if(!AtlasVisible(at.y) || trace&&j==9&&!unlocked)continue;
            Vector2 pin=AtlasPoint(at);
            Vector2 p=pin;
            // The oil workshop, bell courtyard and sail terrace have finds at
            // identical horizontal coordinates on two floors. Offset the glyph,
            // never the route. Use leaders so both targets are legible at 1x.
            for(int trial=0;trial<9;trial++)
            {
                bool collision=false;
                Rect probe=new Rect(p.x-7,p.y-7,14,14);
                foreach(Rect r in AtlasReserved)if(r.Overlaps(probe)){collision=true;break;}
                if(!collision)break;
                float a=trial*Mathf.PI*.25f;
                p=pin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(trial<8?21:32);
            }
            if(p!=pin)AtlasStroke(pin,p,AtlasPale,1.3f);
            bool done=trace?(kept&(1<<j))!=0:read[i];
            AtlasReserved.Add(new Rect(p.x-7,p.y-7,14,14));
            AtlasGem(p,8,AtlasPaper);
            AtlasGem(p,5.5f,done?AtlasPale:trace?AtlasGold:AtlasGreen);
            if(done)AtlasGem(p,3,AtlasPaper);
            float d=(AtlasMouse-p).magnitude;
            if(d<best&&AtlasMouse.x>AtlasBar)
            {
                best=d;
                AtlasHint=(at.y>=2?"屋脊":"街巷")+"    /    "+(trace?relics[j]:halls[i].title)+(done?"    ·    已寻":"    ·    未寻");
            }
        }
        HarbourPins(ref best);
        AtlasGem(hero,15+Mathf.Sin(Time.unscaledTime*4)*2,AtlasPaper);
        AtlasGem(hero,11,AtlasWhite);AtlasGem(hero,8,AtlasPaper);AtlasGem(hero,5,AtlasGold);
        AtlasName(hero,"你在这里",AtlasGold,true);
        if(guide==LampGuide&&AtlasFloor!=2)AtlasName(AtlasPoint(Mooring(selectedLamp)),moorings[selectedLamp],FerryInk,true);
        if(guide==StoryGuide&&AtlasVisible(traces[Goal].y))
            AtlasName(AtlasPoint(traces[Goal]),"目标 · "+relics[Goal],AtlasGold,true);
        if(AtlasFloor!=2)for(int i=0;i<districts.Length;i++)AtlasName(AtlasPoint(districts[i]),names[i],AtlasWhite,true);
        if(AtlasFloor!=1)
        {
            AtlasName(AtlasPoint(traces[2]),"绛帆屋脊",AtlasGold);
            AtlasName(AtlasPoint(traces[11]),"空秤庭",AtlasGold);
            AtlasName(AtlasPoint(traces[5]),"听铜阁",AtlasGold);
            AtlasName(AtlasPoint(traces[12]),"白芷医舍",AtlasWhite);
            AtlasName(AtlasPoint(traces[4]),"引星灯台",AtlasWhite);
        }
        if(AtlasFloor!=2)AtlasName(AtlasPoint(traces[8]),"盐饼坊",AtlasGreen);
    }
    void AtlasButton(Rect r,string s,bool active,Color ink)
    {
        if(active||r.Contains(AtlasMouse))AtlasFill(r,active?ink:AtlasRule);
        AtlasText(r,s,active?AtlasPaper:AtlasWhite,16,true);
    }
    void AtlasProgress(int y,string title,int count,int total,Color tint)
    {
        AtlasGem(new Vector2(28,y+13),6,tint);
        AtlasText(new Rect(45,y,104,26),title,AtlasWhite);
        AtlasText(new Rect(155,y,70,26),count+" / "+total,tint,16,true);
        float step=198f/total;
        for(int j=0;j<total;j++)AtlasFill(new Rect(22+j*step,y+31,step-3,4),j<count?tint:AtlasRule);
    }
    void AtlasPanel()
    {
        AtlasFill(new Rect(0,0,AtlasBar,AtlasH),AtlasSide);
        AtlasFill(new Rect(AtlasBar-1,0,1,AtlasH),AtlasRule);
        AtlasText(new Rect(20,18,200,26),"波 塞 冬 章    /    城 郭 图",AtlasGold,14);
        AtlasText(new Rect(18,43,204,50),"余火天街",AtlasWhite,33);
        AtlasFill(new Rect(20,103,200,1),AtlasRule);
        AtlasText(new Rect(20,115,200,30),"楼层    TAB",AtlasPale,15);
        for(int i=0;i<3;i++)AtlasButton(AtlasLevelBox(i),AtlasLevels[i],i==AtlasFloor,AtlasGreen);
        AtlasFill(new Rect(20,201,200,1),AtlasRule);
        AtlasText(new Rect(20,211,200,30),"引路    G",AtlasPale,15);
        for(int i=0;i<6;i++)
        {
            if(i==StoryGuide&&delivered||i==LampGuide&&boats==5)continue;
            var box=AtlasGuideBox(i);
            if(box.Contains(AtlasMouse)||guide==i)AtlasFill(box,new Color32(29,64,67,255));
            if(i>0)AtlasFill(new Rect(31,box.y+16,26,3),AtlasColors[i]);
            AtlasText(new Rect(70,box.y,144,34),AtlasGuides[i],guide==i?AtlasWhite:AtlasPale);
            if(i==guide)AtlasGem(new Vector2(202,box.y+17),5,AtlasColors[i]);
        }
        AtlasFill(new Rect(20,412,200,1),AtlasRule);
        int total=0;
        foreach(bool v in read)if(v)total++;
        AtlasProgress(428,"居民旧记",Marks,traces.Length,AtlasGold);
        AtlasProgress(477,"街巷遗物",total,read.Length,AtlasGreen);
        AtlasProgress(526,"引航灯",boats,5,FerryInk);
        AtlasText(new Rect(21,568,200,28),"点击紫色标记追踪渡船",AtlasPale,15);
        AtlasButton(AtlasResetBox,"复位视图    HOME",false,AtlasPale);
        AtlasButton(AtlasBackBox,"返回街巷    M",true,AtlasGold);
    }
    void AtlasRose()
    {
        // North uses the same projected world-Z direction as the drawn routes.
        Vector2 p=new(AtlasBar+79,AtlasH-115);
        Vector2 n=AtlasLocal(Vector3.forward).normalized, e=new(-n.y,n.x);
        for(int j=0;j<24;j++)
        {
            float a=j*Mathf.PI/12;
            Vector2 d=n*Mathf.Cos(a)+e*Mathf.Sin(a);
            AtlasStroke(p+d*(j%6==0?24:30),p+d*34,j%6==0?AtlasPale:AtlasRule,j%6==0?2:1);
        }
        AtlasStroke(p+e*5,p+n*31,AtlasGold,2);
        AtlasStroke(p-e*5,p+n*31,AtlasGold,2);
        AtlasStroke(p+e*5,p-n*22,AtlasPale,1.4f);
        AtlasStroke(p-e*5,p-n*22,AtlasPale,1.4f);
        AtlasGem(p,5,AtlasGold);
        var mark=p+n*47;
        AtlasText(new Rect(mark.x-12,mark.y-11,24,22),"北",AtlasGold,15,true);
    }
    void DrawAtlas()
    {
        if(Screen.width<1 || Screen.height<1)return;
        AtlasLayout();
        var sheet=AtlasLayer();
        Matrix4x4 old=paper;

        AtlasMatrix=Matrix4x4.Scale(new Vector3(AtlasUnit,AtlasUnit,1));
        paper=AtlasMatrix;
        try
        {
            AtlasFill(new Rect(0,0,AtlasW,AtlasH),AtlasPaper);
            var center=AtlasCentre+AtlasPan;
            float side=256*AtlasScale;
            StartFill(sheet);
            Rectangle(new Rect(center.x-side/2,center.y-side/2,side,side),Color.white);
            EndFill();
            Color grid=new Color32(148,207,196,19);
            float step=AtlasScale*10;
            for(float x=center.x%step;x<AtlasW;x+=step)AtlasFill(new Rect(x,0,1,AtlasH),grid);
            for(float y=center.y%step;y<AtlasH;y+=step)AtlasFill(new Rect(AtlasBar,y,AtlasW,1),grid);
            AtlasStreetPoints.Clear();
            AtlasRoutes(true);AtlasRoutes(false);
            AtlasMarks();
            if(AtlasZoom<=1.01f)AtlasRose();
            AtlasFill(new Rect(AtlasBar,0,AtlasW-AtlasBar,43),AtlasPaper);
            AtlasFill(new Rect(AtlasBar,AtlasH-43,AtlasW-AtlasBar,43),AtlasPaper);
            AtlasText(new Rect(AtlasBar+24,0,355,43),"探索暂停    /    "+(here.y>=2?"屋脊":"街巷"),AtlasPale,15);
            AtlasText(new Rect(AtlasBar+24,AtlasH-43,680,43),AtlasHint??(guide==LampGuide?"五渡引航    /    先击退守灯人，再靠近火盆按 E。":guide==StoryGuide?Objective+"      滚轮缩放    左键拖动":"滚轮缩放     左键拖动     悬停查看地名     蓝灰线为旧城道路"),AtlasHint==null?AtlasPale:AtlasGold,15);
            float metres=AtlasZoom<2?20:10, len=metres*AtlasScale/Span;
            AtlasFill(new Rect(AtlasW-27-len,22,len,2),AtlasPale);
            AtlasFill(new Rect(AtlasW-27-len,18,2,6),AtlasPale);
            AtlasFill(new Rect(AtlasW-29,18,2,6),AtlasPale);
            AtlasText(new Rect(AtlasW-85-len,0,56,43),metres+" 米",AtlasPale,14);
            AtlasPanel();
        }
        finally {paper=old;}
    }
}
