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
        const float QuakeWindup=1.2f;
        public float QuakeCharge { get; private set; }

        void Quake()
        {
            var at=Center;
            void Cast(bool gold)
            {
                Color tint=gold?Gold:Ice;
                During(0,QuakeWindup,p=>{
                    if(!gold)
                    {
                        QuakeCharge=p<1?p:0;
                        Boss.RaiseTrident(Mathf.Min(p*1.6f,(1-p)*7));
                    }
                    // The wind-up contracts; only the outgoing rings can deal damage.
                    float r=Mathf.Lerp(4.6f,1.35f,p);
                    for(int i=0;i<8;i++)
                    {
                        float yaw=i*45;
                        Arc(at,r,p>.82f?White:tint,.15f,29,yaw);
                        var tip=at+Turn(Vector3.forward,yaw)*r;
                        for(int s=-1;s<=1;s+=2)
                            Line(tip,tip+Turn(Vector3.forward,yaw+s*35)*.55f,.11f,tint);
                    }
                },gold);
                After(QuakeWindup-.43f,()=>room.Sound.Play(Cue.Draw),gold);
                After(QuakeWindup-.16f,()=>room.Sound.Play(Cue.Full),gold);
                Ripple(at,QuakeWindup,10,gold);
                Ripple(at,QuakeWindup+.7f,8,gold);
                Ripple(at,QuakeWindup+1.6f,12,gold);
            }
            Cast(false);
            Remember(()=>{ Phantom(at); Cast(true); });
            Offer("重奏震波",4.55f,()=>Ripple(Hero,.1f,14,false,true));
        }

        void WarnWall(TideRoute route,Color tint,float p)
        {
            for(int sign=-1;sign<=1;sign+=2)
            {
                float u=route.gap+sign*TideRoute.HalfGap;
                if(route.LaneEnds(u,out float start,out float end))
                    Line(route.Point(u,start),route.Point(u,end),.075f,Safe);
            }
            // At an oblique angle the very first front touches only a corner.
            // Animated arrows along the incoming edges show the full direction.
            for(float u=-route.width+.8f;u<route.width;u+=1.6f)
            {
                if(route.SafeLane(u) || !route.LaneEnds(u,out float start,out float end) || end-start<2) continue;
                Vector3 foot=route.Point(u,start+.12f);
                Vector3 tip=foot+route.direction*(.88f+.85f*p);
                Line(foot,tip,.09f,tint);
                for(int sign=-1;sign<=1;sign+=2)
                    Line(tip,tip-route.direction*.4f+route.across*(sign*.28f),.105f,tint);
            }
        }

        void Wall(TideRoute route,float warning,float travel,bool gold=false,bool flood=false)
        {
            Color tint=gold?Gold:Ice;
            bool reflected=false, hit=false;
            float reached=-route.extent;
            void Front(float v,Color c,float thick,float h)
            {
                if(!route.Front(v,out float lo,out float hi)) return;
                float left=Mathf.Min(route.gap-TideRoute.HalfGap,hi);
                float right=Mathf.Max(route.gap+TideRoute.HalfGap,lo);
                if(left>lo) Line(route.Point(lo,v),route.Point(left,v),thick,c,h);
                if(right<hi) Line(route.Point(right,v),route.Point(hi,v),thick,c,h);
            }
            During(0,warning,p=>{ if(!reflected) WarnWall(route,tint,p); },gold);
            After(warning,()=>{ if(!reflected) room.Sound.Play(gold?Cue.Note:Cue.Heavy); },gold);
            During(warning,travel,p=>{
                if(reflected) return;
                reached=Mathf.Lerp(-route.extent,route.extent,p);
                Front(reached,tint,.47f,.68f);
                Front(reached-.45f,gold?White:Sea,.31f,.29f);
                if(hit || Mathf.Abs(route.Along(Hero)-reached)>.55f || route.SafeLane(route.Lane(Hero))) return;
                hit=true;
                if(flood && OnPlatform(Hero)) return;
                Hurt(route.Origin(Hero,-route.extent),gold?7:10);
            },gold);
            if(!gold && !flood)
                Offer("反推巨浪",warning+travel,()=>{
                    reflected=true;
                    // Before launch, sweep back across the full room. After launch,
                    // reverse the current front and trace each target's own lane.
                    float anchor=reached+route.extent<.1f?route.extent:reached;
                    var struck=new HashSet<CombatEnemy>();
                    During(0,(anchor+route.extent)/12,p=>{
                        float v=Mathf.Lerp(anchor,-route.extent,p);
                        if(route.Front(v,out float lo,out float hi))
                            Line(route.Point(lo,v),route.Point(hi,v),.55f,Purple,.64f);
                        foreach(var enemy in room.Enemies)
                        {
                            if(enemy.Life<=0 || struck.Contains(enemy)) continue;
                            var at=Flat(enemy.transform.position);
                            if(Mathf.Abs(route.Along(at)-v)>.72f) continue;
                            var path=at-route.Origin(at,anchor);
                            if(room.Blocked(at-path,path)) continue;
                            struck.Add(enemy);
                            enemy.Damage(room.Player.ScaleDamage(110),-route.direction*1.4f,false,false,Contact.Music);
                        }
                    });
                });
        }

        TideRoute? openingRoute;
        // A fixed route for training scenarios. Ordinary encounters sample a new heading on every cast.
        public void SetOpeningWave(float yaw,float gapOffset)
        {
            if(opening) openingRoute=new TideRoute(bounds,Turn(Vector3.back,yaw),gapOffset);
        }

        float CastWall()
        {
            var route=openingRoute ?? new TideRoute(bounds,Turn(Vector3.back,UnityEngine.Random.Range(0f,360f)),
                Mathf.Min(bounds.width,bounds.height)*UnityEngine.Random.Range(.20f,.36f)*(UnityEngine.Random.value<.5f?-1:1));
            openingRoute=null;
            const float warning=.85f;
            float travel=route.extent*2/9;
            Wall(route,warning,travel);
            if(Boss.HasEcho)
            {
                After(.8f,()=>{ Boss.Echoes++; Caption="回响之潮"; Wall(route,warning,travel,true); });
                Remember(()=>{ Phantom(route.Origin(route.Point(route.gap,0),-route.extent)); Wall(route,warning,travel,true); });
            }
            // Longer diagonal sweeps get enough time to leave the arena before the next move.
            return warning+travel+(Boss.HasEcho?1.2f:.5f);
        }
    }
}
