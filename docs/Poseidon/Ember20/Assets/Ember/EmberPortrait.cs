using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

// A presentation-only mannequin shares the exact play meshes. Displaying a
// weapon does not swap, transform or advance the combat player's equipment.
internal sealed partial class EmberCast
{
    Transform court;
    Figure exhibit;
    public void Conceal(){if(court)court.gameObject.SetActive(false);}
    public Vector3 Present(int model,float yaw,float t)
    {
        if(!court)
        {
            court=new GameObject("Gallery · studio").transform;
            court.position=V(0,200,0);
            var dummy=BoneAt(court,"Bearer",zero);
            exhibit=Add(figures[0].hero,null,dummy);
            BoneAt(court,"Suncourt · lapis and brass",zero,Plinth);
        }
        if(!court.gameObject.activeSelf)court.gameObject.SetActive(true);
        var r=exhibit;
        r.owner.localRotation=Quaternion.Euler(0,yaw,0);
        float breath=Sin(t*2.53f);
        for(int j=0;j<5;j++)
        {
            bool on=j==model||j==4&&model==2;
            if(r.gear[j].gameObject.activeSelf!=on)r.gear[j].gameObject.SetActive(on);
        }
        var hip=up*(.87f+.012f*breath);
        r.spine.localPosition=hip;
        r.spine.localRotation=Quaternion.Euler(1.7f*breath,-6,1.7f);
        r.neck.localRotation=Quaternion.Euler(-2+breath,8+2*Cos(t),-3.4f);
        r.robe.localRotation=Quaternion.Euler(12+2*breath,7,3*Sin(t*2));
        var prop=r.weapon;
        prop.localPosition=hip+V(0,.206f,.007f);
        prop.localRotation=model switch
        {
            0=>Quaternion.Euler(-12+breath,3,6),
            1=>Quaternion.Euler(0,7,-15),
            2=>Quaternion.Euler(13+breath,0,0),
            _=>Quaternion.Euler(-3+breath,2,0)
        };
        var nock=bowGrip+V(.06f,.041f,-.422f);
        Segment(r.highString,BowEnd(1,false),nock);
        Segment(r.lowString,BowEnd(-1,false),nock);
        r.arrow.localPosition=nock;
        for(int i=0;i<2;i++)
        {
            int side=i==0?-1:1;
            var hand=model switch
            {
                1=>side<0?bowGrip:nock+right*.052f,
                2=>Grip(side),
                3=>side<0?V(-.36f,.24f,.54f):V(.107f,.236f,.488f),
                _=>Haft(side<0?.58f:.297f)
            };
            var grip=prop.localPosition+prop.localRotation*hand;
            var shoulder=hip+r.spine.localRotation*V(side*.283f,.539f,0);
            Bend(r.arms,i,shoulder,grip,V(side*.61f,-.92f,-.47f),.349f);
            var foot=V(side*.191f,.108f,side*.154f);
            Bend(r.legs,i,hip+V(.132f*side,-.063f,0),foot,V(.16f*side,0,1),.372f);
            r.boots[i].localPosition=foot;
            r.boots[i].localRotation=Quaternion.Euler(0,side*15,0);
        }
        return court.position;
    }
    static void Plinth(EmberChisel m)
    {
        m.Lathe(zero,I,24,0x10222B,new(1.47f,-.52f,1.47f),new(1.31f,-.245f,1.31f),new(1.17f,-.044f,1.17f));
        m.Rod(down*.25f,down*.221f,1.321f,1.319f,Bronze,24);
        m.Rod(down*.135f,down*.111f,1.24f,1.24f,Gold,24);
        m.Rod(down*.052f,down*.001f,1.223f,1.204f,0x2C5355,24);
        for(int j=0;j<32;j++)
        {
            var rot=Quaternion.Euler(0,j*11.25f,0);
            m.Box(rot*V(0,-.084f,1.211f),V(.086f,.036f,.027f),j%2==0?Gold:Bronze,rot);
        }
        m.Box(V(0,-.597f,0),V(30,.106f,20),0x0E202C);
        m.Box(V(0,2,4.47f),V(30,18,.22f),0x0D2536);
        for(int i=-13;i<=13;i++)
        {
            float x=i*.442f;
            m.Box(V(x,2,4.27f),V(.434f,8,.17f),i%2==0?0x123740:0x143F46,Quaternion.Euler(0,i%2==0?-12:12,0));
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<3;i++)
            {
                var a=V(side*(1.48f+i*.097f),1.37f,3.86f);
                m.Box(a,V(i==0?.017f:.01f,5.2f,.021f),i==0?Bronze:0x67462B);
            }
            var p=V(1.836f*side,0,3.72f);
            m.Rod(p+down*.6f,p+up*4,.144f,.11f,0x10212B,10);
            m.Rod(p+up*1.42f,p+up*1.46f,.145f,.145f,Bronze,10);
        }
    }
}

public sealed partial class KiteWalk
{
    bool portrait;
    int studyWeapon;
    float studyYaw,studyTime,studySize,turnVelocity;
    Vector3 previousCursor;
    readonly string[] armsName={"月镰","日弓","双刃","弦琴"};
    readonly string[] armsDetail={"长柄弧刃    /    近身横扫","蓄力引弦    /    远距射击","左右连击    /    突进追敌","拨弦唤音    /    激励自身"};
    void OpenPortrait()
    {
        portrait=true;
        studyWeapon=room.Player.Form.Model;
        studySize=1.53f;studyTime=0;studyYaw=157;turnVelocity=0;
        previousCursor=Input.mousePosition;
        FramePortrait();
    }
    void ClosePortrait()
    {
        portrait=false;
        cast.Conceal();
        Follow();
    }
    void PortraitInput(bool escape)
    {
        if(escape||Input.GetKeyDown(KeyCode.C)){ClosePortrait();return;}
        var dt=Min(.05f,Time.unscaledDeltaTime);
        studyTime+=dt;
        if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.Q))studyWeapon=(studyWeapon+1)%4;
        float speed=Input.GetKey(KeyCode.A)?-92:Input.GetKey(KeyCode.D)?92:0;
        turnVelocity=Mathf.Lerp(turnVelocity,speed,1-Exp(-15*dt));
        if(Input.GetMouseButton(0)&&!Input.GetMouseButtonDown(0))
        {
            studyYaw-=(Input.mousePosition.x-previousCursor.x)*264/Max(1,Screen.width);
            turnVelocity=0;
        }
        else studyYaw+=turnVelocity*dt;
        previousCursor=Input.mousePosition;
        studySize=Clamp(studySize-Input.mouseScrollDelta.y*.113f,.81f,1.84f);
        FramePortrait();
    }
    void FramePortrait()
    {
        var scene=cast.Present(studyWeapon,studyYaw,studyTime);
        cam.nearClipPlane=.12f;cam.farClipPlane=22;
        cam.orthographicSize=studySize*Max(1,1.76f/cam.aspect);
        cam.transform.rotation=Quaternion.Euler(10,0,0);
        float focal=1.104f+Clamp01((1.54f-studySize)*1.36f)*.408f;
        cam.transform.position=scene+up*focal-right*(cam.aspect*cam.orthographicSize*.29f)-cam.transform.forward*7;
    }
    void PortraitInfo(float w,float h)
    {
        float width=Clamp(w*.294f,298,426);
        AtlasFill(new Rect(0,0,width,h),new Color32(6,23,31,244));
        AtlasFill(new Rect(width,0,2,h),AtlasRule);
        float left=width*.118f;
        float area=width-2*left;
        void Line(float y,float height,string s,int size,Color color)=>AtlasText(new Rect(left,y,area,height),s,color,size);
        Line(48,28,"余 火 天 街    /    人 物",15,AtlasGold);
        Line(88,70,"阿波罗",46,AtlasWhite);
        Line(166,30,"A  P  O  L  L  O",16,AtlasPale);
        AtlasFill(new Rect(left,221,area,1),AtlasRule);
        Line(251,28,"武器预览      0"+(studyWeapon+1)+"    /    04",15,AtlasGold);
        Line(301,46,armsName[studyWeapon],29,AtlasWhite);
        Line(356,26,armsDetail[studyWeapon],15,AtlasPale);
        for(int i=0;i<4;i++)AtlasGem(new Vector2(left+7+i*29,421),i==studyWeapon?7:5,i==studyWeapon?AtlasGold:AtlasRule);
        Line(h-187,32,"左键拖动 / A D    转身",16,AtlasWhite);
        Line(h-151,32,"滚轮    拉近或拉远",16,AtlasWhite);
        Line(h-115,32,"Tab    下一件武器",16,AtlasWhite);
        Line(h-60,31,"C   /   Esc     返回街巷",16,AtlasGold);
    }
}
