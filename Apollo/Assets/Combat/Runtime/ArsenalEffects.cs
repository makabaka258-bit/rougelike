using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;
using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class CombatRoom
    {
        sealed class DelayedStrike
        {
            internal Vector3 center;
            internal float delay,radius;
            internal int amount,remaining;
            internal AttackStamp stamp;
        }
        readonly List<DelayedStrike> pendingAreas=new();
        internal void ScheduleStrike(Vector3 p,float r,int amount,AttackStamp stamp,int count,float delay)
        {
            pendingAreas.Add(new DelayedStrike{center=p,radius=r,delay=delay,amount=amount,stamp=stamp,remaining=count});
        }

        void TickAreas(float dt)
        {
            for(int i=pendingAreas.Count-1;i>=0;i--)
            {
                var wave=pendingAreas[i];
                if((wave.delay-=dt)>0) continue;
                bool rain=wave.stamp.model==15;
                Ring(wave.center,wave.radius,rain?Ice:Gold,.16f);
                for(int j=0;j<9;j++)
                    Flash(wave.center+Turn(Vector3.forward,j*137+wave.remaining*41)*wave.radius*(j/10f)+Vector3.up*.7f,
                        new Vector3(.07f,rain?1.45f:.64f,.07f),rain?Ice:Gold,.115f);
                foreach(var e in enemies)
                {
                    if(!e.Targetable) continue;
                    var delta=Flat(e.transform.position-wave.center);
                    if(delta.magnitude<=wave.radius && !Blocked(wave.center,delta))
                        e.Damage(wave.amount,delta.normalized*(rain?.03f:.52f),contact:rain?Contact.Arrow:Contact.Finisher,attack:wave.stamp);
                }
                wave.delay+=.2f;
                if(--wave.remaining==0) pendingAreas.RemoveAt(i);
            }
        }

        internal void Bolt(Vector3 p,Vector3 axis,int damage,float reach,AttackStamp attack)
        {
            var s=AddShot(p,axis,false,Ice,.13f,GameData.SunBow.speed,damage);
            s.attack=attack;
            s.time=reach/s.velocity.magnitude;
            s.bolt=true;
        }
        readonly Dictionary<CombatEnemy,(int id,int count)> boltHits=new();
        bool AcceptBolt(CombatEnemy target,AttackStamp stamp)
        {
            if(stamp.stage!=4) return true;
            boltHits.TryGetValue(target,out var previous);
            int count=previous.id==stamp.id?previous.count+1:1;
            boltHits[target]=(stamp.id,count);
            return count<=3;
        }
    }

    public sealed partial class ApolloPlayer
    {
        sealed class Disc
        {
            internal Vector3 start,axis,position;
            internal float side,reach,age;
            internal bool split;
            internal int damage;
            internal bool returning;
            internal AttackStamp stamp;
            internal Transform art;
            internal readonly HashSet<CombatEnemy> touched=new();
        }
        readonly List<Disc> discs=new();
        bool recalling,queuedSlash;
        public int Flying=>discs.Count;
        internal void FinishArsenal(){ClearDiscs(); ShowForm();}

        void LaunchDiscs(bool wheel,float reach,int damage,bool split)
        {
            for(int j=0;j<(wheel?1:2);j++)
            {
                float side=wheel?0:j==0?-1:1;
                var root=Group(transform,"Solar disc",Vector3.zero);
                for(int k=0;k<10;k++)
                    Box(root,Room.stone,k%2==0?Gold:White,Turn(Vector3.forward,k*36)*.36f,new Vector3(.25f,.09f,.09f),k*36);
                root.localScale=Vector3.one*(wheel?1.65f:.89f);
                root.position=transform.position+Vector3.up*.72f;
                discs.Add(new Disc{start=transform.position,position=transform.position,axis=Aim,split=split,
                    side=side,reach=reach,damage=damage,stamp=LastAttack,art=root});
            }
            forms[Form.Model].gameObject.SetActive(false);
        }

        void ClearDiscs()
        {
            foreach(var d in discs) if(d.art) Destroy(d.art.gameObject);
            discs.Clear();
            recalling=queuedSlash=false;
        }

        void TickDiscs(float dt)
        {
            for(int i=discs.Count-1;i>=0;i--)
            {
                var d=discs[i];
                if(!d.returning && recalling) Return(d);
                d.age+=dt;
                float t=Mathf.Clamp01(d.age/(recalling?GameData.Arms.recall:GameData.Arms.flight));
                var to=d.returning?transform.position:d.start+d.axis*d.reach;
                var next=Vector3.Lerp(d.start,to,t)+Turn(d.axis,90)*((recalling?0:d.side)*Mathf.Sin(t*Mathf.PI)*d.reach*.14f);
                if(d.split && !d.returning)
                {
                    // Keep the two halves together through the contact point before they fan out.
                    float length=t*d.reach;
                    const float hub=.96f;
                    next=d.start+d.axis*Mathf.Min(length,hub)+Turn(d.axis,d.side*35)*Mathf.Max(0,length-hub);
                }
                var path=Flat(next-d.position);
                bool wall=Physics.Raycast(d.position+Vector3.up*.68f,path.normalized,out var hit,path.magnitude,CombatRoom.Walls);
                if(wall) path=path.normalized*hit.distance;
                foreach(var e in Room.Enemies)
                {
                    if(!e.Targetable || d.touched.Contains(e)) continue;
                    var delta=Flat(e.transform.position-d.position);
                    var nearest=path*Mathf.Clamp01(Vector3.Dot(delta,path)/Mathf.Max(.0001f,path.sqrMagnitude));
                    if((delta-nearest).magnitude>(d.side==0?1:.74f) || Room.Blocked(d.position,delta)) continue;
                    d.touched.Add(e);
                    e.Damage(d.damage,path.normalized*.13f,contact:Contact.Blade,attack:d.stamp);
                    if(LastAttack.id==d.stamp.id) ConfirmHit();
                    if(d.side==0) AccelerateWheel();
                }
                d.position+=path;
                d.art.position=d.position+Vector3.up*.72f;
                d.art.rotation=Quaternion.Euler(0,d.age*850,0);
                if(t<1 && !wall) continue;
                if(!d.returning) Return(d);
                else
                {
                    Destroy(d.art.gameObject);
                    discs.RemoveAt(i);
                    if(discs.Count==0)
                    {
                        forms[Form.Model].gameObject.SetActive(true);
                        recalling=false;
                        if(queuedSlash) {chain=GameData.Input.morph;queuedSlash=false;}
                    }
                }
            }
        }

        static void Return(Disc d)
        {
            d.start=d.position;
            d.age=0;
            d.returning=true;
            d.touched.Clear();
        }
    }
}
