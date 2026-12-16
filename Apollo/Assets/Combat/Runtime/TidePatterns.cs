using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    public sealed partial class PoseidonDuel
    {
        // Reuse the warning geometry across casts. All impact shapes use ground-plane coordinates.
        readonly List<Transform> pool = new();
        int used, visible;
        static readonly Color Sea=Hex("2EAAF4");
        static readonly Color Safe=Hex("62FFBD");
        void Mark(Vector3 p,Vector3 size,Color c,float yaw=0)
        {
            if(used==pool.Count) pool.Add(Box(marks,room.stone,c,Vector3.zero,Vector3.one));
            var t=pool[used++];
            if(!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            t.SetPositionAndRotation(p+Vector3.up*.15f,Quaternion.Euler(0,yaw,0));
            t.localScale=size;
            Paint(t,c);
        }
        void Line(Vector3 a,Vector3 b,float width,Color c,float height=.055f)
        {
            var v=b-a;
            Mark((a+b)*.5f+Vector3.up*(height*.5f),new Vector3(width,height,v.magnitude),
                c,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg);
        }
        void Arc(Vector3 at,float r,Color c,float width=.09f,float degrees=360,float facing=0)
        {
            int count=Mathf.CeilToInt(degrees/12);
            float step=degrees/count;
            for(int i=0;i<count;i++)
            {
                float yaw=facing+(i+.5f)*step-degrees*.5f;
                Mark(at+Turn(Vector3.forward,yaw)*r,new Vector3(r*step*.018f,width,width),c,yaw);
            }
        }
        void Phantom(Vector3 at)
        {
            During(0,.64f,p=>{
                Mark(at+Vector3.up*(1+p*.6f),new Vector3(.72f,1.42f,.72f),Gold,45);
                Arc(at,1+p,Gold);
            },true);
            room.Sound.Play(Cue.Note);
        }

        void Pillar(Vector3 at,float radius,float delay,bool gold=false,bool friendly=false)
        {
            Color tint=friendly?Purple:gold?Gold:Ice;
            During(0,delay,p=>{
                Arc(at,radius,tint,.12f);
                Arc(at,radius*p,gold||friendly?White:Sea);
            },gold);
            After(delay,()=>{
                if(friendly) Friendly(x=>(x-at).magnitude<=radius,96,at);
                else if((Hero-at).magnitude<=radius) Hurt(at,radius>2?13:8);
                room.Sound.Play(Cue.Heavy);
                During(0,.32f,p=>{
                    float h=3.5f*(1-p);
                    for(int i=0;i<8;i++)
                        Mark(at+Turn(Vector3.forward,45*i)*radius*.73f+Vector3.up*h*.5f,
                            new Vector3(.26f,h,.26f),tint,45*i);
                },gold);
            },gold);
        }

        void Columns()
        {
            var points=new Vector3[5];
            for(int i=0;i<5;i++)
            {
                int j=i;
                After(.4f*j,()=>{
                    points[j]=Hero;
                    Pillar(points[j],j==4?2.2f:1.1f,.7f);
                    if(j==4)
                    {
                        Remember(()=>{
                            Phantom(points[0]);
                            for(int k=0;k<5;k++)
                            {
                                int index=k;
                                After(.4f*k,()=>Pillar(points[index],index==4?2.2f:1.1f,.7f,true),true);
                            }
                        });
                        Offer("召回水柱",3.2f,()=>Pillar(Center,2.2f,.38f,false,true));
                    }
                });
            }
        }

        void Ripple(Vector3 from,float delay,float speed,bool gold=false,bool friendly=false)
        {
            bool hit=false;
            float range=Mathf.Min(26,bounds.size.magnitude);
            Color tint=gold?Gold:friendly?Purple:Ice;
            var struck=friendly?new HashSet<CombatEnemy>():null;
            During(0,delay,p=>Arc(from,1.7f-p,tint),gold);
            After(delay,()=>room.Sound.Play(Cue.Heavy),gold);
            During(delay,range/speed,p=>{
                float r=p*range;
                Arc(from,r,tint,.23f);
                bool Crossed(Vector3 x)=>Mathf.Abs((x-from).magnitude-r)<.42f+speed*delta*.5f;
                if(friendly) Friendly(Crossed,82,from,struck);
                else if(!hit && Crossed(Hero)) { hit=true; Hurt(from,8); }
            },gold);
        }
        void Quake()
        {
            var at=Center;
            void Cast(bool gold)
            {
                Ripple(at,.65f,10,gold);
                Ripple(at,1.35f,8,gold);
                Ripple(at,2.25f,12,gold);
            }
            Cast(false);
            Remember(()=>{ Phantom(at); Cast(true); });
            Offer("重奏震波",4,()=>Ripple(Hero,.1f,14,false,true));
        }

        // For a vertical wave, u is the horizontal lane. Swapping axes gives a lateral wave.
        void Wall(bool lateral,bool reverse,float gap,float warning,bool gold=false,bool flood=false)
        {
            float lo=lateral?bounds.yMin:bounds.xMin, hi=lateral?bounds.yMax:bounds.xMax;
            float start=lateral?bounds.xMin:bounds.yMin, end=lateral?bounds.xMax:bounds.yMax;
            if(!reverse) (start,end)=(end,start);
            float travel=Mathf.Abs(end-start)/(flood?13:9);
            Vector3 Point(float u,float v)=>lateral?new Vector3(v,0,u):new Vector3(u,0,v);
            float Lane(Vector3 p)=>lateral?p.z:p.x;
            float Along(Vector3 p)=>lateral?p.x:p.z;
            Color tint=gold?Gold:Ice;
            bool reflected=false, hit=false;
            float reached=start;
            const float halfGap=1.65f;
            void Front(float v,Color c,float thick,float h)
            {
                Line(Point(lo,v),Point(gap-halfGap,v),thick,c,h);
                Line(Point(gap+halfGap,v),Point(hi,v),thick,c,h);
            }
            During(0,warning,p=>{
                if(reflected) return;
                Front(start,tint,.12f+p*.5f,.23f);
                for(int j=-1;j<=1;j+=2)
                    Line(Point(gap+halfGap*j,start),Point(gap+halfGap*j,end),.065f,Safe);
            },gold);
            After(warning,()=>{ if(!reflected) room.Sound.Play(gold?Cue.Note:Cue.Heavy); },gold);
            During(warning,travel,p=>{
                if(reflected) return;
                reached=Mathf.Lerp(start,end,p);
                Front(reached,tint,.47f,.68f);
                Front(reached+Mathf.Sign(start-end)*.45f,gold?White:Sea,.31f,.29f);
                if(hit || Mathf.Abs(Along(Hero)-reached)>.55f || Mathf.Abs(Lane(Hero)-gap)<halfGap) return;
                hit=true;
                if(flood && OnPlatform(Hero)) return;
                Hurt(Point(Lane(Hero),start),gold?7:10);
            },gold);
            if(!gold && !flood)
                Offer("反推巨浪",warning+travel,()=>{
                    reflected=true;
                    float anchor=reached;
                    float target=start;
                    // A reply during the wind-up starts at Apollo's end of the lane.
                    if(Mathf.Abs(anchor-start)<.1f) anchor=end;
                    var struck=new HashSet<CombatEnemy>();
                    During(0,Mathf.Abs(target-anchor)/12,p=>{
                        float v=Mathf.Lerp(anchor,target,p);
                        Line(Point(lo,v),Point(hi,v),.55f,Purple,.64f);
                        Friendly(x=>Mathf.Abs(Along(x)-v)<.72f,110,Point(Lane(Center),anchor),struck);
                    });
                });
        }

        void CastWall()
        {
            float gap=bounds.center.x+bounds.width*UnityEngine.Random.Range(.16f,.29f)*(UnityEngine.Random.value<.5f?-1:1);
            Wall(false,false,gap,.85f);
            if(Boss.HasEcho)
            {
                After(.8f,()=>{ Boss.Echoes++; Caption="回响之潮"; Wall(false,false,gap,.85f,true); });
                Remember(()=>{ Phantom(new Vector3(gap,0,bounds.yMax)); Wall(false,false,gap,.85f,true); });
            }
        }
    }
}
