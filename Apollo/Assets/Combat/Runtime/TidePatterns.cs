using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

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
            Detail(Cue.Note);
        }

        void Pillar(Vector3 at,float radius,float delay,int damage,bool gold=false,bool friendly=false)
        {
            Color tint=friendly?Purple:gold?Gold:Ice;
            During(0,delay,p=>{
                Arc(at,radius,tint,.12f);
                Arc(at,radius*p,gold||friendly?White:Sea);
            },gold);
            After(delay,()=>{
                if(friendly) Friendly(x=>(x-at).magnitude<=radius,GameData.Columns.replyDamage,at);
                else if((Hero-at).magnitude<=radius) Hurt(at,damage,false);
                Detail(Cue.Heavy);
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
            var points=new Vector3[GameData.Columns.count];
            for(int i=0;i<GameData.Columns.count;i++)
            {
                int j=i;
                After(GameData.Columns.interval*j,()=>{
                    points[j]=Hero;
                    Pillar(points[j],j==GameData.Columns.count-1?GameData.Columns.large:GameData.Columns.small,GameData.Columns.warning,j==GameData.Columns.count-1?GameData.Columns.heavy:GameData.Columns.hit);
                    if(j==GameData.Columns.count-1)
                    {
                        Remember(()=>{
                            Phantom(points[0]);
                            for(int k=0;k<GameData.Columns.count;k++)
                            {
                                int index=k;
                                After(GameData.Columns.interval*k,()=>Pillar(points[index],index==GameData.Columns.count-1?GameData.Columns.large:GameData.Columns.small,GameData.Columns.warning,index==GameData.Columns.count-1?GameData.Columns.heavy:GameData.Columns.hit,true),true);
                            }
                        });
                        Offer("召回水柱",GameData.Columns.reply,()=>Pillar(Center,GameData.Columns.large,GameData.Columns.replyWarn,0,false,true));
                    }
                });
            }
        }

        void Ripple(Vector3 from,float delay,float speed,bool gold=false,bool friendly=false)
        {
            bool hit=false;
            float range=Mathf.Min(GameData.Quake.range,bounds.size.magnitude);
            Color tint=gold?Gold:friendly?Purple:Ice;
            var struck=friendly?new HashSet<CombatEnemy>():null;
            During(0,delay,p=>Arc(from,1.7f-p,tint),gold);
            After(delay,()=>Detail(Cue.Heavy),gold);
            During(delay,range/speed,p=>{
                float r=p*range;
                Arc(from,r,tint,.23f);
                bool Crossed(Vector3 x)=>Mathf.Abs((x-from).magnitude-r)<GameData.Quake.width+speed*delta*.5f;
                if(friendly) Friendly(Crossed,GameData.Quake.replyDamage,from,struck);
                else if(!hit && Crossed(Hero)) { hit=true; Hurt(from,GameData.Quake.damage,false); }
            },gold);
        }
        static float QuakeWindup=>GameData.Quake.startup;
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
                After(QuakeWindup-.43f,()=>Detail(Cue.Draw),gold);
                After(QuakeWindup-.16f,()=>Detail(Cue.Full),gold);
                Ripple(at,QuakeWindup,GameData.Quake.speed1,gold);
                Ripple(at,QuakeWindup+GameData.Quake.second,GameData.Quake.speed2,gold);
                Ripple(at,QuakeWindup+GameData.Quake.third,GameData.Quake.speed3,gold);
            }
            Cast(false);
            Remember(()=>{ Phantom(at); Cast(true); });
            Offer("重奏震波",GameData.Quake.reply,()=>Ripple(Hero,.1f,GameData.Quake.replySpeed,false,true));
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
            After(warning,()=>{ if(!reflected) Detail(gold?Cue.Note:Cue.Heavy); },gold);
            During(warning,travel,p=>{
                if(reflected) return;
                reached=Mathf.Lerp(-route.extent,route.extent,p);
                Front(reached,tint,.47f,.68f);
                Front(reached-.45f,gold?White:Sea,.31f,.29f);
                if(hit || Mathf.Abs(route.Along(Hero)-reached)>GameData.Wall.width || route.SafeLane(route.Lane(Hero))) return;
                hit=true;
                if(flood && OnPlatform(Hero)) return;
                Hurt(route.Origin(Hero,-route.extent),flood?GameData.Atlantis.waveDamage:gold?GameData.Wall.echoDamage:GameData.Wall.damage,false);
            },gold);
            if(!gold && !flood)
                Offer("反推巨浪",warning+travel,()=>{
                    reflected=true;
                    // Before launch, sweep back across the full room. After launch,
                    // reverse the current front and trace each target's own lane.
                    float anchor=reached+route.extent<.1f?route.extent:reached;
                    var struck=new HashSet<CombatEnemy>();
                    During(0,(anchor+route.extent)/GameData.Wall.backSpeed,p=>{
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
                            enemy.Damage(room.Player.ScaleDamage(GameData.Wall.replyDamage),-route.direction*1.4f,false,false,Contact.Music,source:DamageSource.Counter);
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
                Mathf.Min(bounds.width,bounds.height)*UnityEngine.Random.Range(GameData.Wall.gapMin,GameData.Wall.gapMax)*(UnityEngine.Random.value<.5f?-1:1));
            openingRoute=null;
            float warning=GameData.Wall.warning;
            float travel=route.extent*2/GameData.Wall.speed;
            Wall(route,warning,travel);
            if(Boss.HasEcho)
            {
                After(GameData.Wall.echoDelay,()=>{
                    Boss.Echoes++;
                    Caption="回响之潮";
                    room.Sound.Manager.Play(Audio.SoundId.SeaEcho);
                    Wall(route,warning,travel,true);
                });
                Remember(()=>{ Phantom(route.Origin(route.Point(route.gap,0),-route.extent)); Wall(route,warning,travel,true); });
            }
            // Longer diagonal sweeps get enough time to leave the arena before the next move.
            return warning+travel+(Boss.HasEcho?GameData.Wall.echoRest:GameData.Wall.rest);
        }
    }
}
