using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class PoseidonDuel
    {
        void Chase(float seconds,float speed)
        {
            During(0,seconds,p=>{
                Vector3 v=Hero-Center;
                Face(v);
                if(v.magnitude<GameData.Combo.stopRange) return;
                motor.Move(v.normalized*(delta*speed));
                room.Constrain(Boss.transform,motor.radius);
            });
        }

        void Swing(Vector3 at,Vector3 dir,float arc,float radius,float delay,bool back,
                   bool gold=false,CombatEnemy arm=null,int damage=-1)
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
                if((Hero-at).magnitude<=radius && Vector3.Angle(Hero-at,dir)<=arc*.5f) Hurt(at,damage<0?GameData.Combo.swingDamage:damage);
                Detail(Cue.Reap);
                During(0,.17f,p=>Line(at,at+Turn(dir,(p-.5f)*arc*(back?-1:1))*radius,.26f,gold?Gold:Ice,.46f),gold);
            },gold);
        }

        void Combo()
        {
            Chase(GameData.Combo.approach,GameData.Combo.speed);
            Vector3 first=default, second=default, d1=default, d2=default;
            After(GameData.Combo.approach,()=>{
                first=Center; d1=Boss.transform.forward;
                Swing(first,d1,GameData.Combo.arc1,GameData.Combo.radius1,GameData.Combo.warn1,false);
            });
            After(GameData.Combo.second,()=>{
                Face(Hero-Center);
                second=Center; d2=Boss.transform.forward;
                Swing(second,d2,GameData.Combo.arc2,GameData.Combo.radius2,GameData.Combo.warn2,true,damage:GameData.Combo.secondDamage);
            });
            After(GameData.Combo.chase,()=>Chase(GameData.Combo.burst,GameData.Combo.burstSpeed));
            After(GameData.Combo.third,()=>{
                var target=Inside(Center+Boss.transform.forward*GameData.Combo.reach,.35f);
                Pillar(target,GameData.Combo.radius3,GameData.Combo.warn3,GameData.Combo.slamDamage);
                Remember(()=>{
                    Phantom(first);
                    Swing(first,d1,GameData.Combo.arc1,GameData.Combo.radius1,GameData.Combo.echoWarn,false,true);
                    After(GameData.Combo.echo2,()=>Swing(second,d2,GameData.Combo.arc2,GameData.Combo.radius2,GameData.Combo.warn2,true,true,damage:GameData.Combo.secondDamage),true);
                    After(GameData.Combo.echo3,()=>Pillar(target,GameData.Combo.radius3,GameData.Combo.warn3,GameData.Combo.slamDamage,true),true);
                });
            });
        }

        void Rush()
        {
            During(0,GameData.Rush.lockTime,p=>{
                Face(Hero-Center);
                Line(Center,Inside(Center+Boss.transform.forward*GameData.Rush.maxPath,0),.12f,Ice);
            });
            After(GameData.Rush.lockTime,()=>{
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
            float distance=PathLength(at,dir,GameData.Rush.maxPath);
            Vector3 side=Turn(dir,90);
            float warning=gold?GameData.Rush.echoWarn:GameData.Rush.windup;
            bool hit=false;
            Color tint=gold?Gold:Ice;
            During(0,warning,p=>{
                for(int s=-1;s<=1;s+=2)
                    Line(at+side*s,at+dir*distance+side*s,.11f,tint);
            },gold);
            During(warning,distance/GameData.Rush.speed,p=>{
                Vector3 front=at+dir*(distance*p);
                if(!gold)
                {
                    motor.Move(front-Center);
                    room.Constrain(Boss.transform,motor.radius);
                    front=Center;
                }
                Line(front-side,front+side,.53f,tint,.65f);
                if(!hit && (Hero-front).magnitude<GameData.Rush.radius) { Hurt(at,GameData.Rush.damage); hit=true; }
            },gold);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 offset=side*s;
                During(warning+GameData.Rush.sideDelay,GameData.Rush.sideTime,p=>{
                    var a=at+offset*(1+p*GameData.Rush.sideRange);
                    Line(a,a+dir*distance,.32f,tint,.36f);
                    var nearest=a+dir*Mathf.Clamp(Vector3.Dot(Hero-a,dir),0,distance);
                    if(!hit && (Hero-nearest).magnitude<GameData.Rush.sideWidth) { Hurt(at,GameData.Rush.sideDamage); hit=true; }
                },gold);
            }
            if(!gold && distance<GameData.Rush.maxPath-.01f)
                After(warning+distance/GameData.Rush.speed,()=>{
                    Caption="撞墙 · 眩晕"; Hint="趁机反击";
                    Boss.Stun(GameData.Rush.stun);
                    room.Ring(Center,1.65f,Gold);
                    Detail(Cue.Heavy);
                });
        }

        void Whirlpool()
        {
            bool inverted=false;
            var origin=Inside(Hero,3);
            var sites=new[]{origin+Vector3.left*GameData.Vortex.spacing,origin+Vector3.right*GameData.Vortex.spacing};
            Offer("逆转漩涡",GameData.Vortex.reply,()=>inverted=true);
            foreach(var at in sites)
            {
                float pulse=0;
                During(0,GameData.Vortex.startup,p=>Arc(at,GameData.Vortex.radius*p,Ice));
                During(GameData.Vortex.startup,GameData.Vortex.life,p=>{
                    var tint=inverted?Purple:Ice;
                    Arc(at,GameData.Vortex.radius,tint);
                    Arc(at,GameData.Vortex.core,tint,.15f);
                    for(int i=0;i<3;i++) Arc(at,1.65f,tint,.13f,66,i*120+(inverted?-1:1)*p*1100);
                    var v=at-Hero;
                    if(!inverted && v.magnitude<GameData.Vortex.radius && !room.Player.Dashing && !room.Blocked(Hero,v))
                    {
                        heroMotor.Move(v.normalized*(delta*GameData.Vortex.strength));
                        room.Constrain(room.Player.transform,heroMotor.radius);
                        if(v.magnitude<GameData.Vortex.core && clock>=pulse) { Hurt(at,GameData.Vortex.damage,false); pulse=clock+GameData.Vortex.interval; }
                    }
                    if(inverted && clock>=pulse)
                    {
                        Friendly(x=>(x-at).magnitude<GameData.Vortex.replyRadius,GameData.Vortex.replyDamage,at);
                        pulse=clock+GameData.Vortex.replyInterval;
                    }
                    if(p>.84f) Arc(at,GameData.Vortex.radius*(p-.84f)/.16f,White);
                });
                After(GameData.Vortex.startup+GameData.Vortex.life,()=>{
                    if(inverted) Friendly(x=>(x-at).magnitude<GameData.Vortex.replyRadius,GameData.Vortex.replyFinal,at);
                    else if((Hero-at).magnitude<GameData.Vortex.radius) Hurt(at,GameData.Vortex.final,false);
                    room.Ring(at,GameData.Vortex.radius,inverted?Purple:Ice);
                });
            }
        }

        void Summon()
        {
            for(int i=-1;i<=1;i+=2)
            {
                var at=Inside(Hero,GameData.Beast.offset+.4f)+Vector3.right*(i*GameData.Beast.offset);
                if(Physics.CheckSphere(at+Vector3.up*.8f,.5f,CombatRoom.Walls) || (at-Center).magnitude<1.4f)
                    at=Inside(at+Vector3.forward*(at.z>bounds.center.y?-GameData.Beast.offset:GameData.Beast.offset),1);
                During(0,GameData.Beast.startup,p=>Arc(at,p,Ice));
                After(GameData.Beast.startup,()=>{
                    if(Physics.CheckSphere(at+Vector3.up*.8f,.48f,CombatRoom.Walls)) return;
                    var arm=Hazard(EnemyKind.Tentacle,at,GameData.Beast.life);
                    for(int n=0;n<GameData.Beast.count;n++)
                    {
                        int style=(n+(at.x<Hero.x?0:1))%3;
                        After(GameData.Beast.first+n*GameData.Beast.interval,()=>ArmStrike(arm,style));
                    }
                });
            }
        }
        void ArmStrike(CombatEnemy arm,int style)
        {
            if(arm.Life<=0) return;
            Vector3 at=Flat(arm.transform.position),dir=(Hero-at).normalized;
            if(dir==Vector3.zero) dir=Vector3.forward;
            arm.transform.rotation=Quaternion.LookRotation(dir);
            if(style==1) { Swing(at,dir,GameData.Beast.arc,GameData.Beast.swing,GameData.Beast.warn,false,false,arm,GameData.Beast.swingDamage); return; }
            var target=Hero;
            During(0,GameData.Beast.warn,p=>{
                if(arm.Life<=0) return;
                if(style==2) Arc(target,GameData.Beast.rootRange,Ice,.14f);
                else Line(at,at+dir*GameData.Beast.thrust,GameData.Beast.width*2,Sea,.04f);
            });
            After(GameData.Beast.warn,()=>{
                if(arm.Life<=0) return;
                if(style==2)
                {
                    room.Ring(target,GameData.Beast.rootRange,Ice);
                    if((Hero-target).magnitude<GameData.Beast.rootRange && !room.Player.Invulnerable && !room.Blocked(at,Hero-at))
                        rootUntil=clock+GameData.Beast.rootTime;
                }
                else
                {
                    var offset=Hero-at;
                    if(Vector3.Dot(offset,dir)>=0 && Vector3.Dot(offset,dir)<=GameData.Beast.thrust &&
                        Mathf.Abs(Vector3.Dot(offset,Turn(dir,90)))<GameData.Beast.width) Hurt(at,GameData.Beast.damage);
                    During(0,.2f,p=>Line(at,at+dir*GameData.Beast.thrust,GameData.Beast.width*2,Ice,.5f));
                }
            });
        }

        Vector3 Pad(int side)=>new Vector3(bounds.center.x+side*bounds.width*GameData.Atlantis.offset,0,bounds.center.y);
        bool OnPlatform(Vector3 p)=>(p-Pad(1)).magnitude<GameData.Atlantis.radius || (p-Pad(-1)).magnitude<GameData.Atlantis.radius;
        void Atlantis()
        {
            During(0,GameData.Atlantis.surface,p=>{
                for(int i=-1;i<=1;i+=2)
                {
                    Arc(Pad(i),GameData.Atlantis.radius,Safe,.22f);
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
                var route=new TideRoute(bounds,Turn(Vector3.back,side*90),0);
                After(i*GameData.Atlantis.interval,()=>Wall(route,GameData.Atlantis.warn,route.extent*2/GameData.Atlantis.speed,false,true));
            }
            After(GameData.Atlantis.land,()=>{
                Hint="躲开落地重砸";
                var at=Center;
                var v=Hero-at;
                var landing=at+v.normalized*PathLength(at,v.normalized,v.magnitude);
                Face(v);
                Pillar(landing,GameData.Atlantis.slam,GameData.Atlantis.windup,GameData.Atlantis.slamDamage);
                During(0,GameData.Atlantis.windup,p=>{
                    Leap=1.65f*4*p*(1-p);
                    motor.Move(Vector3.Lerp(at,landing,p)-Center);
                    room.Constrain(Boss.transform,motor.radius);
                });
            });
        }

        void Strings()
        {
            for(int i=0;i<GameData.Strings.count;i++)
            {
                int index=i;
                After(GameData.Strings.interval*i,()=>{
                    var at=Hero;
                    Vector3 dir=Turn(Vector3.forward,GameData.Strings.angle*index);
                    During(0,GameData.Strings.startup,p=>Line(at-dir*GameData.Strings.length,at+dir*GameData.Strings.length,p<.86f?.09f:.38f,Gold));
                    After(GameData.Strings.startup,()=>{
                        Detail(Cue.Note);
                        if(Mathf.Abs(Vector3.Dot(Hero-at,Turn(dir,90)))<GameData.Strings.width &&
                            Mathf.Abs(Vector3.Dot(Hero-at,dir))<=GameData.Strings.length) Hurt(at,GameData.Strings.damage);
                        During(0,.13f,p=>Line(at-dir*GameData.Strings.length,at+dir*GameData.Strings.length,.75f,Gold,.65f));
                    });
                });
            }
        }
    }
}
