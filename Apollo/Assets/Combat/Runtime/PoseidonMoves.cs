using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    public sealed partial class PoseidonDuel
    {
        void Chase(float seconds,float speed)
        {
            During(0,seconds,p=>{
                Vector3 v=Hero-Center;
                Face(v);
                if(v.magnitude<1.7f) return;
                motor.Move(v.normalized*(delta*speed));
                room.Constrain(Boss.transform,motor.radius);
            });
        }

        void Swing(Vector3 at,Vector3 dir,float arc,float radius,float delay,bool back,
                   bool gold=false,CombatEnemy arm=null)
        {
            float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
            bool Alive()=>arm==null || arm.Life>0;
            During(0,delay,p=>{
                if(!Alive()) return;
                Arc(at,radius,gold?Gold:Ice,.13f,arc,yaw);
                for(int s=-1;s<=1;s+=2) Line(at,at+Turn(dir,s*arc*.5f)*radius,.075f,gold?Gold:Ice);
                Arc(at,radius*p,gold?White:Sea,.085f,arc,yaw);
            },gold);
            After(delay,()=>{
                if(!Alive()) return;
                if((Hero-at).magnitude<=radius && Vector3.Angle(Hero-at,dir)<=arc*.5f) Hurt(at,9);
                room.Sound.Play(Cue.Reap);
                During(0,.17f,p=>Line(at,at+Turn(dir,(p-.5f)*arc*(back?-1:1))*radius,.26f,gold?Gold:Ice,.46f),gold);
            },gold);
        }

        void Combo()
        {
            Chase(.62f,7);
            Vector3 first=default, second=default, d1=default, d2=default;
            After(.62f,()=>{
                first=Center; d1=Boss.transform.forward;
                Swing(first,d1,160,3.65f,.48f,false);
            });
            After(1.28f,()=>{
                Face(Hero-Center);
                second=Center; d2=Boss.transform.forward;
                Swing(second,d2,200,3.85f,.5f,true);
            });
            After(1.95f,()=>Chase(.3f,9));
            After(2.3f,()=>{
                var target=Inside(Center+Boss.transform.forward*1.75f,.35f);
                Pillar(target,2.45f,.8f);
                Remember(()=>{
                    Phantom(first);
                    Swing(first,d1,160,3.65f,.55f,false,true);
                    After(.75f,()=>Swing(second,d2,200,3.85f,.5f,true,true),true);
                    After(1.5f,()=>Pillar(target,2.45f,.8f,true),true);
                });
            });
        }

        void Rush()
        {
            During(0,.55f,p=>{
                Face(Hero-Center);
                Line(Center,Inside(Center+Boss.transform.forward*10,0),.12f,Ice);
            });
            After(.55f,()=>{
                var at=Center;
                var dir=Boss.transform.forward;
                Charge(at,dir,false);
                Remember(()=>{ Phantom(at); Charge(at,dir,true); });
            });
        }

        float PathLength(Vector3 at,Vector3 dir,float max)
        {
            float distance=max;
            if(Physics.SphereCast(at+Vector3.up*.85f,.66f,dir,out var wall,max,CombatRoom.Walls,QueryTriggerInteraction.Ignore))
                distance=wall.distance;
            var edge=Inside(at+dir*distance,.66f);
            if(Mathf.Abs(dir.x)>.001f) distance=Mathf.Min(distance,Mathf.Abs((edge.x-at.x)/dir.x));
            if(Mathf.Abs(dir.z)>.001f) distance=Mathf.Min(distance,Mathf.Abs((edge.z-at.z)/dir.z));
            return distance;
        }
        void Charge(Vector3 at,Vector3 dir,bool gold)
        {
            float distance=PathLength(at,dir,12);
            Vector3 side=Turn(dir,90);
            float warning=gold?.7f:.3f;
            bool hit=false;
            Color tint=gold?Gold:Ice;
            During(0,warning,p=>{
                for(int s=-1;s<=1;s+=2)
                    Line(at+side*s,at+dir*distance+side*s,.11f,tint);
            },gold);
            During(warning,distance/19,p=>{
                Vector3 front=at+dir*(distance*p);
                if(!gold)
                {
                    motor.Move(front-Center);
                    room.Constrain(Boss.transform,motor.radius);
                    front=Center;
                }
                Line(front-side,front+side,.53f,tint,.65f);
                if(!hit && (Hero-front).magnitude<1.2f) { Hurt(at,12); hit=true; }
            },gold);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 offset=side*s;
                During(warning+.2f,.66f,p=>{
                    var a=at+offset*(1+p*1.65f);
                    Line(a,a+dir*distance,.32f,tint,.36f);
                    var nearest=a+dir*Mathf.Clamp(Vector3.Dot(Hero-a,dir),0,distance);
                    if(!hit && (Hero-nearest).magnitude<.52f) { Hurt(at,7); hit=true; }
                },gold);
            }
            if(!gold && distance<11.99f)
                After(warning+distance/19,()=>{
                    Caption="撞墙 · 眩晕"; Hint="趁机反击";
                    Boss.Stun(1.2f);
                    room.Ring(Center,1.65f,Gold);
                    room.Sound.Play(Cue.Heavy);
                });
        }

        void Whirlpool()
        {
            bool inverted=false;
            var origin=Inside(Hero,3);
            var sites=new[]{origin+Vector3.left*2.35f,origin+Vector3.right*2.35f};
            Offer("逆转漩涡",5.5f,()=>inverted=true);
            foreach(var at in sites)
            {
                float pulse=0;
                During(0,.55f,p=>Arc(at,2.65f*p,Ice));
                During(.55f,5,p=>{
                    var tint=inverted?Purple:Ice;
                    Arc(at,2.65f,tint);
                    Arc(at,.87f,tint,.15f);
                    for(int i=0;i<3;i++) Arc(at,1.65f,tint,.13f,66,i*120+(inverted?-1:1)*p*1100);
                    var v=at-Hero;
                    if(!inverted && v.magnitude<2.65f && !room.Player.Dashing && !room.Blocked(Hero,v))
                    {
                        heroMotor.Move(v.normalized*(delta*3.4f));
                        room.Constrain(room.Player.transform,heroMotor.radius);
                        if(v.magnitude<.87f && clock>=pulse) { Hurt(at,5); pulse=clock+.8f; }
                    }
                    if(inverted && clock>=pulse)
                    {
                        Friendly(x=>(x-at).magnitude<3.6f,20,at);
                        pulse=clock+.6f;
                    }
                    if(p>.84f) Arc(at,2.65f*(p-.84f)/.16f,White);
                });
                After(5.55f,()=>{
                    if(inverted) Friendly(x=>(x-at).magnitude<3.6f,66,at);
                    else if((Hero-at).magnitude<2.65f) Hurt(at,11);
                    room.Ring(at,2.65f,inverted?Purple:Ice);
                });
            }
        }

        void Summon()
        {
            for(int i=-1;i<=1;i+=2)
            {
                var at=Inside(Hero,3.4f)+Vector3.right*(i*3);
                if(Physics.CheckSphere(at+Vector3.up*.8f,.5f,CombatRoom.Walls) || (at-Center).magnitude<1.4f)
                    at=Inside(at+Vector3.forward*(at.z>bounds.center.y?-3:3),1);
                During(0,.6f,p=>Arc(at,p,Ice));
                After(.6f,()=>{
                    if(Physics.CheckSphere(at+Vector3.up*.8f,.48f,CombatRoom.Walls)) return;
                    var arm=room.Spawn(EnemyKind.Tentacle,at);
                    arms.Add(arm);
                    for(int n=0;n<3;n++)
                    {
                        int style=(n+arms.Count-1)%3;
                        After(.35f+n*1.95f,()=>ArmStrike(arm,style));
                    }
                    After(6.1f,()=>{ arms.Remove(arm); room.RemoveSummon(arm); });
                });
            }
        }
        void ArmStrike(CombatEnemy arm,int style)
        {
            if(arm.Life<=0) return;
            Vector3 at=Flat(arm.transform.position),dir=(Hero-at).normalized;
            if(dir==Vector3.zero) dir=Vector3.forward;
            arm.transform.rotation=Quaternion.LookRotation(dir);
            if(style==1) { Swing(at,dir,175,4,.72f,false,false,arm); return; }
            var target=Hero;
            During(0,.72f,p=>{
                if(arm.Life<=0) return;
                if(style==2) Arc(target,1.35f,Ice,.14f);
                else Line(at,at+dir*6,1.25f,Sea,.04f);
            });
            After(.72f,()=>{
                if(arm.Life<=0) return;
                if(style==2)
                {
                    room.Ring(target,1.35f,Ice);
                    if((Hero-target).magnitude<1.35f && !room.Player.Invulnerable && !room.Blocked(at,Hero-at))
                        rootUntil=clock+.55f;
                }
                else
                {
                    var offset=Hero-at;
                    if(Vector3.Dot(offset,dir)>=0 && Vector3.Dot(offset,dir)<=6 &&
                        Mathf.Abs(Vector3.Dot(offset,Turn(dir,90)))<.63f) Hurt(at,8);
                    During(0,.2f,p=>Line(at,at+dir*6,1.25f,Ice,.5f));
                }
            });
        }

        Vector3 Pad(int side)=>new Vector3(bounds.center.x+side*bounds.width*.18f,0,bounds.center.y);
        bool OnPlatform(Vector3 p)=>(p-Pad(1)).magnitude<1.85f || (p-Pad(-1)).magnitude<1.85f;
        void Atlantis()
        {
            During(0,4.75f,p=>{
                for(int i=-1;i<=1;i+=2)
                {
                    Arc(Pad(i),1.85f,Safe,.22f);
                    Arc(Pad(i),1.56f,Safe);
                }
                float fade=Mathf.Min(1,Mathf.Min(p,1-p)*7);
                var deep=Color.Lerp(Hex("314064"),Hex("154965"),fade);
                Mark(new Vector3(bounds.center.x,-.096f,bounds.center.y),
                    new Vector3(bounds.width,.018f,bounds.height),deep);
                for(int i=0;i<24;i++)
                {
                    float x=bounds.xMin+(.5f+i)*bounds.width/24;
                    float z=bounds.center.y+Mathf.Sin(i*17.2f+p*5)*bounds.height*.39f;
                    Mark(new Vector3(x,-.067f,z),new Vector3(.08f,.037f,.5f+i%3),Hex("246680"));
                }
            });
            for(int i=0;i<4;i++)
            {
                int side=i;
                After(i*.83f,()=>Wall(side%2==1,side>=2,side%2==1?bounds.center.y:bounds.center.x,.95f,false,true));
            }
            After(4.55f,()=>{
                Hint="躲开落地重砸";
                var at=Center;
                var v=Hero-at;
                var landing=at+v.normalized*PathLength(at,v.normalized,v.magnitude);
                Face(v);
                Pillar(landing,3.1f,.88f);
                During(0,.88f,p=>{
                    Leap=1.65f*4*p*(1-p);
                    motor.Move(Vector3.Lerp(at,landing,p)-Center);
                    room.Constrain(Boss.transform,motor.radius);
                });
            });
        }

        void Strings()
        {
            for(int i=0;i<5;i++)
            {
                int index=i;
                After(.46f*i,()=>{
                    var at=Hero;
                    Vector3 dir=Turn(Vector3.forward,36*index);
                    During(0,.82f,p=>Line(at-dir*12,at+dir*12,p<.86f?.09f:.38f,Gold));
                    After(.82f,()=>{
                        room.Sound.Play(Cue.Note);
                        if(Mathf.Abs(Vector3.Dot(Hero-at,Turn(dir,90)))<.43f &&
                            Mathf.Abs(Vector3.Dot(Hero-at,dir))<=12) Hurt(at,8);
                        During(0,.13f,p=>Line(at-dir*12,at+dir*12,.75f,Gold,.65f));
                    });
                });
            }
        }
    }
}
