using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed class CombatTuning
    {
        public float movement=GameData.Feel.movement, attackRate=GameData.Feel.attackRate, startup=GameData.Feel.startup, recovery=GameData.Feel.recovery, comboWindow=GameData.Feel.comboWindow;
        public float dashLength=GameData.Feel.dashLength, recharge=GameData.Feel.recharge, immunity=GameData.Feel.immunity;
        public float impact=GameData.Feel.impact, shake=GameData.Feel.shake, volume=GameData.Feel.volume, aimAssist=GameData.Feel.aimAssist, stickAssist=GameData.Feel.stickAssist;
    }

    public enum Contact { Light, Blade, Reap, Finisher, Arrow, Piercer, Music, Hazard, Player }

    public sealed partial class CombatRoom
    {
        CombatTuning tuning;
        public CombatTuning Tuning { get=>tuning??=new CombatTuning(); set=>tuning=value; }
        public CombatSound Sound { get; private set; }
        public Vector3 AppliedKick { get; set; }
        Vector3 impulse;
        float shakeTime, attackSpacing;
        public Vector3 CameraKick => Paused || shakeTime<=0 ? Vector3.zero :
            impulse * (Mathf.Cos((GameData.Impact.duration-shakeTime)*77) * shakeTime/GameData.Impact.duration * Tuning.shake);

        // Hit-stop belongs to the striking action and its target, never to the room clock.
        public float Impact(Vector3 point,int damage,bool incoming=false,Contact kind=Contact.Light,
                            Vector3 direction=default,bool kill=false)
        {
            if(incoming) kind=Contact.Player;
            float duration=kind switch
            {
                Contact.Blade=>GameData.Impact.Blade, Contact.Reap=>GameData.Impact.Reap, Contact.Finisher=>GameData.Impact.Finisher,
                Contact.Arrow=>GameData.Impact.Arrow, Contact.Piercer=>GameData.Impact.Piercer, Contact.Music=>GameData.Impact.Music,
                Contact.Hazard=>0, Contact.Player=>GameData.Impact.Player, _=>GameData.Impact.defaultStop
            };
            duration*=Tuning.impact;
            if(kind is Contact.Reap or Contact.Blade or Contact.Finisher or Contact.Light or Contact.Player)
                Player.FreezeStrike(duration);
            bool heavy=kill || incoming || damage>=GameData.Impact.heavy;
            if (kind!=Contact.Hazard)
            {
                float scale=heavy ? GameData.Impact.strength : kind is Contact.Music or Contact.Arrow ? GameData.Impact.light : GameData.Impact.normal;
                if (scale>=impulse.magnitude*shakeTime/GameData.Impact.duration)
                {
                    Vector3 axis=Flat(direction).normalized;
                    if(axis==Vector3.zero) axis=Player.Aim;
                    impulse=new Vector3(axis.x,axis.z,0)*scale;
                    shakeTime=GameData.Impact.duration;
                }
                Sound.Play(kill ? Cue.Kill : incoming ? Cue.Hurt : heavy ? Cue.Heavy : Cue.Hit);
            }
            for(int i=0;i<(kill?10:5);i++)
            {
                var ray=Turn(Vector3.forward,i*72+damage);
                Flash(point+Vector3.up*.82f+ray*(kill?.86f:.52f),
                      Vector3.one*(heavy?.17f:.105f),incoming?Rose:kill?Gold:White,.1f);
            }
            return duration;
        }

        public bool CanStartAttack(CombatEnemy actor)
        {
            if (attackSpacing>0) return false;
            int count=0;
            foreach(var e in enemies)
                if(e.Life>0 && e.WindingUp && ++count>=GameData.Foes.maxAttackers) return false;
            attackSpacing=actor.Boss ? .28f : GameData.Foes.spacing;
            return true;
        }

        // Choose a visible target in a narrow forward cone. Never turn toward a target behind the player.
        public Vector3 Assist(Vector3 origin,Vector3 axis,float reach,float step,float strength,out float extra)
        {
            extra=0;
            if(strength<=0 || reach<=0) return axis;
            float best=float.MaxValue;
            Vector3 result=axis;
            foreach(var enemy in enemies)
            {
                if(!enemy.Targetable) continue;
                Vector3 offset=Flat(enemy.transform.position-origin);
                float dist=offset.magnitude;
                if(dist>reach+step+.5f || dist<.01f) continue;
                float dot=Vector3.Dot(axis,offset/dist);
                float angle=Mathf.Min(GameData.Assist.maxAngle,GameData.Assist.angle*strength);
                if(dot<Mathf.Cos(angle*Mathf.Deg2Rad) || Blocked(origin,offset)) continue;
                float score=(1-dot)*40+dist*.15f;
                if(score>=best) continue;
                best=score;
                extra=Mathf.Clamp(dist-reach-step+.1f,0,GameData.Assist.step);
                result=Vector3.Slerp(axis,offset/dist,Mathf.Clamp01(GameData.Assist.weight*strength));
            }
            return result.normalized;
        }
    }

    // Sweep the entire angular interval traversed this tick, including at low refresh rates.
    public sealed class MeleeSweep
    {
        readonly HashSet<CombatEnemy> hit = new();
        float radius, push, arc;
        bool mark, pull, running;
        Contact kind;
        int damage;
        public void Clear() { hit.Clear(); running=false; }
        public void Begin(float reach,int amount,bool applyMark,float impulse,float signedArc,bool hook,Contact contact)
        {
            Clear();
            radius=reach;
            push=impulse;
            damage=amount;
            arc=signedArc;
            mark=applyMark;
            pull=hook;
            kind=contact;
            running=true;
        }
        public void Advance(ApolloPlayer player,float from,float to)
        {
            if(!running || to<=from) return;
            var room=player.Room;
            var origin=player.transform.position;
            var axis=player.Aim;
            var middle=Turn(axis,arc*((from+to)*.5f-.5f));
            float half=Mathf.Abs(arc)*(to-from)*.5f;
            foreach(var enemy in room.Enemies)
            {
                if(!enemy.Targetable || hit.Contains(enemy)) continue;
                var v=Flat(enemy.transform.position-origin);
                float distance=v.magnitude;
                float margin=enemy.Boss?GameData.Assist.bossMargin:GameData.Assist.margin;
                float pad=Mathf.Atan2(margin,distance)*Mathf.Rad2Deg;
                if(distance>radius+(pull ? 0 : margin) || Vector3.Angle(middle,v)>half+pad ||
                    (pull && Vector3.Dot(axis,v.normalized)<Mathf.Cos(Mathf.Abs(arc)*.5f*Mathf.Deg2Rad)) ||
                    room.Blocked(origin,v)) continue;
                hit.Add(enemy);
                player.ConfirmHit();
                enemy.Damage(damage,v.normalized*push,mark,false,kind,player.LastAttack);
                if(!mark && hit.Count==1) player.AddNote();
                if(pull && enemy.Life>0)
                {
                    var side=Vector3.Cross(Vector3.up,axis);
                    enemy.PullTo(origin+axis*(enemy.Boss?GameData.Scythe.pullBoss:GameData.Scythe.pullOther)+side*Mathf.Clamp(Vector3.Dot(v,side)*.25f,-1,1));
                }
            }
        }
    }
}
