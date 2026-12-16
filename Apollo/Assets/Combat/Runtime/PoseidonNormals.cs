using UnityEngine;
using static Apollo.Combat.Blocks;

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
            During(0,.45f,p=>{
                Arc(at,3.5f,Ice);
                Arc(at,3.5f*p,Sea,.13f);
                Face(Turn(Vector3.forward,p*230));
            });
            After(.45f,()=>room.Sound.Play(Cue.Reap));
            During(.45f,.36f,p=>{
                float radius=Mathf.Lerp(.8f,3.5f,p);
                Face(Turn(Vector3.forward,230+p*360));
                Arc(at,radius,Ice,.21f);
                Arc(at,radius-.24f,Sea,.12f,150,360*p);
                var distance=(Hero-at).magnitude;
                if(hit || distance>3.5f || Mathf.Abs(distance-radius)>.52f) return;
                hit=true;
                Hurt(at,8);
            });
        }

        void Blades()
        {
            var at=Center;
            var aim=Boss.transform.forward;
            for(int i=0;i<3;i++)
            {
                var dir=Turn(aim,i==0?0:i==1?-23:23);
                float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                float range=PathLength(at,dir,22);
                float launch=.55f+i*.25f;
                bool spent=false;
                During(0,launch,p=>{
                    Line(at,at+dir*range,.055f,p>.8f?White:Sea);
                    Arc(at,1+p,Ice,.1f,43,yaw);
                });
                After(launch,()=>room.Sound.Play(Cue.Shot));
                During(launch,range/11,p=>{
                    if(spent) return;
                    var tip=at+dir*(p*range);
                    Arc(tip-dir*1.45f,1.45f,Ice,.21f,72,yaw);
                    Vector3 v=Hero-tip;
                    if(Mathf.Abs(Vector3.Dot(v,dir))<.54f && Mathf.Abs(Vector3.Dot(v,Turn(dir,90)))<1.1f)
                    {
                        spent=true;
                        Hurt(at,6);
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
                float len=PathLength(from,dir,Mathf.Clamp((Hero-from).magnitude,5,7));
                var p=from+dir*len;
                float dist=(Hero-p).magnitude;
                float cost=Mathf.Abs(dist-2.25f) + (dist<1.3f?8:0)+Mathf.Abs(Vector3.Dot(aim,Hero-p))*.35f
                    +Mathf.Max(0,5-len)*5+(room.Blocked(p,Hero-p)?10:0);
                if(cost<score) { score=cost; target=p; }
            }
            Face(target-from);
            During(0,.4f,p=>{
                Line(from,target,.17f,Ice);
                Arc(target,.85f*p,Ice);
            });
            During(.4f,.35f,p=>{
                motor.Move(Vector3.Lerp(from,target,p)-Center);
                room.Constrain(Boss.transform,motor.radius);
                Arc(Center,1.3f,Ice,.19f,145,Boss.transform.eulerAngles.y);
                Line(from,Center,.6f,Sea);
            });
            After(.75f,()=>{
                var end=Center;
                Face(Hero-end);
                Swing(end,Boss.transform.forward,165,3.7f,.48f,false,damage:10);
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
            During(0,.6f,p=>{
                Arc(at,7,Ice,.11f,90,yaw);
                Arc(at,7*(1-p),Sea,.22f,90,yaw);
                for(int i=-1;i<=1;i+=2) Line(at,at+Turn(dir,45*i)*7,.1f,Ice);
            });
            After(.6f,()=>{
                var v=Hero-at;
                if(v.magnitude>7 || Vector3.Angle(dir,v)>45 || room.Player.Invulnerable ||
                   room.Blocked(at,v) || CoralCover(at,Hero)) return;
                room.Player.Hit(4);
                float pull=Mathf.Clamp(v.magnitude-1.45f,0,3);
                float previous=0;
                During(0,.23f,p=>{
                    if(room.Player.Dashing) pull=0;
                    heroMotor.Move(-v.normalized*(pull*(p-previous)));
                    room.Constrain(room.Player.transform,heroMotor.radius);
                    previous=p;
                    Line(at,Hero,.14f,Ice);
                });
            });
            // The player recovers before the follow-up locks in.
            After(1.12f,()=>{
                Face(Hero-Center);
                Swing(Center,Boss.transform.forward,160,3.85f,.58f,false);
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
                if(along>=0 && along<=1 && (offset-path*along).sqrMagnitude<.56f*.56f) return true;
            }
            return false;
        }

        void Coral()
        {
            var motion=room.Player.Movement;
            var dir=motion.sqrMagnitude>.04f?motion.normalized:Boss.transform.forward;
            var side=Turn(dir,90);
            var predicted=Hero+dir*2.25f;
            // Reserve room for both side clusters along the row, not along its normal.
            float dx=.78f+Mathf.Abs(side.x)*1.82f, dz=.78f+Mathf.Abs(side.z)*1.82f;
            var center=new Vector3(Mathf.Clamp(predicted.x,bounds.xMin+dx,bounds.xMax-dx),0,
                Mathf.Clamp(predicted.z,bounds.yMin+dz,bounds.yMax-dz));
            for(int i=-1;i<=1;i++)
            {
                var at=center+side*i*1.82f;
                // Slide obstructed markers along the normal before the warning starts.
                bool FoundSite(Vector3 site)=>CanOccupy(site,.56f,true) && (Center-site).magnitude>=1.3f;
                for(int j=1;j<=6 && !FoundSite(at);j++)
                    at=center+side*i*1.82f+dir*((j%2==0?-1:1)*((j+1)/2)*1.45f);
                if(!FoundSite(at)) continue;
                During(0,.8f,p=>{
                    Arc(at,.97f,Rose);
                    Arc(at,.97f*p,Ice,.13f);
                });
                After(.8f,()=>{
                    if((Hero-at).magnitude<=.97f) Hurt(at,8);
                    // Don't trap the player or stack character controllers on emergence.
                    if(CanOccupy(at,.56f,true) && (Center-at).magnitude>=1.3f)
                        Hazard(EnemyKind.Coral,at,6);
                    room.Ring(at,.97f,Rose);
                });
            }
        }

        void Bubbles()
        {
            var origin=Center;
            for(int i=-2;i<=2;i++)
            {
                var dir=Turn(Boss.transform.forward,18*i);
                var at=origin+dir*1.2f;
                During(0,.5f,p=>Arc(at,.46f*p,Ice));
                After(.5f,()=>{
                    if(room.Blocked(origin,at-origin)) return;
                    var orb=Hazard(EnemyKind.Bubble,at,5);
                    During(0,5,p=>{
                        if(!orb.Targetable) return;
                        var pos=at+dir*(p*10);
                        if((pos-Inside(pos,.36f)).sqrMagnitude>.001f || room.Blocked(origin,pos-origin) || CoralCover(origin,pos))
                        {
                            orb.gameObject.SetActive(false);
                            return;
                        }
                        orb.transform.position=pos+Vector3.up*(.13f*Mathf.Sin(p*22));
                        if((Hero-pos).sqrMagnitude>.78f*.78f || room.Player.Invulnerable) return;
                        room.Player.Hit(3);
                        slowUntil=clock+1.2f;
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
            During(0,1.5f,p=>{
                var pos=Inside(Vector3.Lerp(start,Hero,p)+Vector3.right*(1.4f*Mathf.Sin(p*Mathf.PI)),.8f);
                Boss.transform.position=pos;
                Arc(pos,1.15f,Sea,.14f);
                Arc(pos,.65f,Ice,.12f,216,p*720);
            });
            After(1.5f,()=>{
                var at=Inside(Hero,.75f);
                Hint="水纹已锁定 · 闪出落点";
                During(0,.65f,p=>{
                    Arc(at,2.5f,Ice,.16f);
                    Arc(at,p*2.5f,White,.1f);
                });
                After(.65f,()=>{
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
                    room.Sound.Play(Cue.Heavy);
                    room.Ring(at,2.5f,Ice);
                    if((Hero-at).magnitude<=2.5f) Hurt(at,12);
                    During(0,.34f,p=>Leap=3.3f*p*(1-p));
                });
            });
        }
    }
}
