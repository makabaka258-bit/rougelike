using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class PoseidonDuel
    {
        float slowUntil;
        public bool Slowed => clock<slowUntil;

        void Spin()
        {
            var at=Center;
            bool hit=false;
            During(0,GameData.Spin.startup,p=>{
                Arc(at,GameData.Spin.radius,Ice);
                Arc(at,GameData.Spin.radius*p,Sea,.13f);
                Face(Turn(Vector3.forward,p*230));
            });
            After(GameData.Spin.startup,()=>Detail(Cue.Reap));
            During(GameData.Spin.startup,GameData.Spin.sweep,p=>{
                float radius=Mathf.Lerp(GameData.Spin.inner,GameData.Spin.radius,p);
                Face(Turn(Vector3.forward,230+p*360));
                Arc(at,radius,Ice,.21f);
                Arc(at,radius-.24f,Sea,.12f,150,360*p);
                var distance=(Hero-at).magnitude;
                if(hit || distance>GameData.Spin.radius || Mathf.Abs(distance-radius)>GameData.Spin.width) return;
                hit=true;
                Hurt(at,GameData.Spin.damage);
            });
        }

        void Blades()
        {
            var at=Center;
            var aim=Boss.transform.forward;
            for(int i=0;i<3;i++)
            {
                var dir=Turn(aim,i==0?0:i==1?-GameData.Blades.angle:GameData.Blades.angle);
                float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                float range=PathLength(at,dir,GameData.Blades.range);
                float launch=GameData.Blades.startup+i*GameData.Blades.interval;
                bool spent=false;
                During(0,launch,p=>{
                    Line(at,at+dir*range,.055f,p>.8f?White:Sea);
                    Arc(at,1+p,Ice,.1f,43,yaw);
                });
                After(launch,()=>Detail(Cue.Shot));
                During(launch,range/GameData.Blades.speed,p=>{
                    if(spent) return;
                    var tip=at+dir*(p*range);
                    if(room.Player.Deflect(Flat(tip-Hero)) && !room.Blocked(Hero,tip-Hero))
                    {
                        spent=true;
                        room.Flash(tip+Vector3.up*.7f,Vector3.one*.45f,Gold,.13f);
                        if(room.Player.Reflecting)
                            room.Bolt(tip,-dir,GameData.Blades.damage,range,room.Player.LastAttack);
                        return;
                    }
                    Arc(tip-dir*1.45f,1.45f,Ice,.21f,72,yaw);
                    Vector3 v=Hero-tip;
                    if(Mathf.Abs(Vector3.Dot(v,dir))<GameData.Blades.depth && Mathf.Abs(Vector3.Dot(v,Turn(dir,90)))<GameData.Blades.width)
                    {
                        spent=true;
                        Hurt(at,GameData.Blades.damage);
                    }
                });
            }
        }

        void Surf()
        {
            var from=Center;
            var aim=Boss.transform.forward;
            // Prefer an open route ending beside Apollo, even when one flank is walled off.
            Vector3 target=from;
            float score=float.MaxValue;
            for(int i=0;i<16;i++)
            {
                var dir=Turn(aim,i*22.5f);
                float len=PathLength(from,dir,Mathf.Clamp((Hero-from).magnitude,GameData.Surf.near,GameData.Surf.far));
                var p=from+dir*len;
                float dist=(Hero-p).magnitude;
                float cost=Mathf.Abs(dist-GameData.Surf.preferred) + (dist<1.3f?8:0)+Mathf.Abs(Vector3.Dot(aim,Hero-p))*GameData.Surf.aimCost
                    +Mathf.Max(0,GameData.Surf.near-len)*5+(room.Blocked(p,Hero-p)?10:0);
                if(cost<score) { score=cost; target=p; }
            }
            Face(target-from);
            During(0,GameData.Surf.startup,p=>{
                Line(from,target,.17f,Ice);
                Arc(target,.85f*p,Ice);
            });
            During(GameData.Surf.startup,GameData.Surf.travel,p=>{
                motor.Move(Vector3.Lerp(from,target,p)-Center);
                room.Constrain(Boss.transform,motor.radius);
                Arc(Center,1.3f,Ice,.19f,145,Boss.transform.eulerAngles.y);
                Line(from,Center,.6f,Sea);
            });
            After(GameData.Surf.startup+GameData.Surf.travel,()=>{
                var end=Center;
                Face(Hero-end);
                Swing(end,Boss.transform.forward,GameData.Surf.arc,GameData.Surf.radius,GameData.Surf.windup,false,damage:GameData.Surf.damage);
                During(0,2,p=>{
                    Line(from,end,.54f*(1-p),Sea);
                    for(int i=0;i<5;i++)
                        Mark(Vector3.Lerp(from,end,(i+p)/5),Vector3.one*(.17f*(1-p)),Ice);
                });
            });
        }

        void Undertow()
        {
            var at=Center;
            var dir=Boss.transform.forward;
            float yaw=Boss.transform.eulerAngles.y;
            During(0,GameData.Undertow.startup,p=>{
                Arc(at,GameData.Undertow.range,Ice,.11f,2*GameData.Undertow.angle,yaw);
                Arc(at,GameData.Undertow.range*(1-p),Sea,.22f,2*GameData.Undertow.angle,yaw);
                for(int i=-1;i<=1;i+=2) Line(at,at+Turn(dir,GameData.Undertow.angle*i)*GameData.Undertow.range,.1f,Ice);
            });
            After(GameData.Undertow.startup,()=>{
                var v=Hero-at;
                if(v.magnitude>GameData.Undertow.range || Vector3.Angle(dir,v)>GameData.Undertow.angle || room.Player.Invulnerable ||
                   room.Blocked(at,v) || CoralCover(at,Hero)) return;
                room.Player.Hit(GameData.Undertow.damage);
                float pull=Mathf.Clamp(v.magnitude-GameData.Undertow.stop,0,GameData.Undertow.pull);
                float previous=0;
                During(0,GameData.Undertow.pullTime,p=>{
                    if(room.Player.Dashing) pull=0;
                    heroMotor.Move(-v.normalized*(pull*(p-previous)));
                    room.Constrain(room.Player.transform,heroMotor.radius);
                    previous=p;
                    Line(at,Hero,.14f,Ice);
                });
            });
            // The player recovers before the follow-up locks in.
            After(GameData.Undertow.follow,()=>{
                Face(Hero-Center);
                Swing(Center,Boss.transform.forward,GameData.Undertow.arc,GameData.Undertow.reach,GameData.Undertow.windup,false,damage:GameData.Undertow.swingDamage);
            });
        }

        bool CanOccupy(Vector3 at,float radius,bool avoidHero)
        {
            if((Inside(at,radius)-at).sqrMagnitude>.001f ||
               Physics.CheckSphere(at+Vector3.up*.8f,radius,CombatRoom.Walls,QueryTriggerInteraction.Ignore))
                return false;
            if(avoidHero && (Hero-at).magnitude<radius+.48f) return false;
            foreach(var obj in summons)
                if(obj.Targetable && obj.Kind!=EnemyKind.Bubble &&
                    (Flat(obj.transform.position)-at).magnitude<radius+.59f) return false;
            return true;
        }

        // Reuse attack targeting and health without turning hazards into room objectives.
        CombatEnemy Hazard(EnemyKind kind,Vector3 at,float seconds)
        {
            var obj=room.Spawn(kind,at);
            summons.Add(obj);
            After(seconds,()=>{
                summons.Remove(obj);
                room.RemoveSummon(obj);
            });
            return obj;
        }

        bool CoralCover(Vector3 from,Vector3 to)
        {
            Vector3 path=to-from;
            if(path.sqrMagnitude<.001f) return false;
            foreach(var coral in summons)
            {
                if(coral.Kind!=EnemyKind.Coral || !coral.Targetable) continue;
                var offset=Flat(coral.transform.position)-from;
                float along=Vector3.Dot(offset,path)/path.sqrMagnitude;
                if(along>=0 && along<=1 && (offset-path*along).sqrMagnitude<GameData.Coral.collision*GameData.Coral.collision) return true;
            }
            return false;
        }

        void Coral()
        {
            var motion=room.Player.Movement;
            var dir=motion.sqrMagnitude>.04f?motion.normalized:Boss.transform.forward;
            var side=Turn(dir,90);
            var predicted=Hero+dir*GameData.Coral.predict;
            // Reserve room for both side clusters along the row, not along its normal.
            float dx=.78f+Mathf.Abs(side.x)*GameData.Coral.spacing, dz=.78f+Mathf.Abs(side.z)*GameData.Coral.spacing;
            var center=new Vector3(Mathf.Clamp(predicted.x,bounds.xMin+dx,bounds.xMax-dx),0,
                Mathf.Clamp(predicted.z,bounds.yMin+dz,bounds.yMax-dz));
            for(int i=-1;i<=1;i++)
            {
                var at=center+side*i*GameData.Coral.spacing;
                // Slide obstructed markers along the normal before the warning starts.
                bool FoundSite(Vector3 site)=>CanOccupy(site,GameData.Coral.collision,true) && (Center-site).magnitude>=1.3f;
                for(int j=1;j<=6 && !FoundSite(at);j++)
                    at=center+side*i*GameData.Coral.spacing+dir*((j%2==0?-1:1)*((j+1)/2)*1.45f);
                if(!FoundSite(at)) continue;
                During(0,GameData.Coral.startup,p=>{
                    Arc(at,GameData.Coral.radius,Rose);
                    Arc(at,GameData.Coral.radius*p,Ice,.13f);
                });
                After(GameData.Coral.startup,()=>{
                    if((Hero-at).magnitude<=GameData.Coral.radius) Hurt(at,GameData.Coral.damage,false);
                    // Don't trap the player or stack character controllers on emergence.
                    if(CanOccupy(at,GameData.Coral.collision,true) && (Center-at).magnitude>=1.3f)
                        Hazard(EnemyKind.Coral,at,GameData.Coral.life);
                    room.Ring(at,GameData.Coral.radius,Rose);
                });
            }
        }

        void Bubbles()
        {
            var origin=Center;
            for(int i=-GameData.Bubbles.pairs;i<=GameData.Bubbles.pairs;i++)
            {
                var dir=Turn(Boss.transform.forward,GameData.Bubbles.angle*i);
                var at=origin+dir*1.2f;
                During(0,GameData.Bubbles.startup,p=>Arc(at,.46f*p,Ice));
                After(GameData.Bubbles.startup,()=>{
                    if(room.Blocked(origin,at-origin)) return;
                    var orb=Hazard(EnemyKind.Bubble,at,GameData.Bubbles.life);
                    During(0,GameData.Bubbles.life,p=>{
                        if(!orb.Targetable) return;
                        var pos=at+dir*(p*GameData.Bubbles.range);
                        if((pos-Inside(pos,.36f)).sqrMagnitude>.001f || room.Blocked(origin,pos-origin) || CoralCover(origin,pos))
                        {
                            orb.gameObject.SetActive(false);
                            return;
                        }
                        orb.transform.position=pos+Vector3.up*(.13f*Mathf.Sin(p*22));
                        if((Hero-pos).sqrMagnitude>GameData.Bubbles.radius*GameData.Bubbles.radius || room.Player.Invulnerable) return;
                        room.Player.Hit(GameData.Bubbles.damage);
                        slowUntil=clock+GameData.Bubbles.slow;
                        orb.gameObject.SetActive(false);
                        room.Ring(pos,.9f,Ice);
                    });
                });
            }
        }

        void ResetDive()
        {
            Boss.Submerge(false);
            Leap=0;
        }
        void Dive()
        {
            var start=Center;
            Boss.Submerge(true);
            During(0,GameData.Dive.track,p=>{
                var pos=Inside(Vector3.Lerp(start,Hero,p)+Vector3.right*(1.4f*Mathf.Sin(p*Mathf.PI)),.8f);
                Boss.transform.position=pos;
                Arc(pos,1.15f,Sea,.14f);
                Arc(pos,.65f,Ice,.12f,216,p*720);
            });
            After(GameData.Dive.track,()=>{
                var at=Inside(Hero,.75f);
                Hint="水纹已锁定 · 闪出落点";
                During(0,GameData.Dive.lockTime,p=>{
                    Arc(at,GameData.Dive.radius,Ice,.16f);
                    Arc(at,p*GameData.Dive.radius,White,.1f);
                });
                After(GameData.Dive.lockTime,()=>{
                    // Keep the telegraphed blast fixed. Find a free landing beside it if occupied.
                    var end=at;
                    if(!CanOccupy(end,.68f,true))
                    {
                        end=start;
                        for(int j=0;j<24;j++)
                        {
                            var candidate=at+Turn(Vector3.forward,j*45)*(1.4f+j/8);
                            if(!CanOccupy(candidate,.68f,true)) continue;
                            end=candidate;
                            break;
                        }
                    }
                    Boss.transform.position=end;
                    ResetDive();
                    Face(Hero-Center);
                    Detail(Cue.Heavy);
                    room.Ring(at,GameData.Dive.radius,Ice);
                    if((Hero-at).magnitude<=GameData.Dive.radius) Hurt(at,GameData.Dive.damage,false);
                    During(0,.34f,p=>Leap=3.3f*p*(1-p));
                });
            });
        }
    }
}
