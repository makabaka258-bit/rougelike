using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    public sealed class CombatTuning
    {
        public float movement=1, attackRate=1, startup=1, recovery=1, comboWindow=.56f;
        public float dashLength=3.25f, recharge=.41f, immunity=.18f;
        public float impact=1, shake=.7f, volume=.55f, aimAssist=1, stickAssist=1.5f;
    }

    public enum Contact { Light, Blade, Reap, Finisher, Arrow, Piercer, Music, Hazard, Player }

    public sealed partial class CombatRoom
    {
        public CombatTuning Tuning { get; set; } = new();
        public CombatSound Sound { get; private set; }
        public Vector3 AppliedKick { get; set; }
        Vector3 impulse;
        float shakeTime, attackSpacing;
        public Vector3 CameraKick => Paused || shakeTime<=0 ? Vector3.zero :
            impulse * (Mathf.Cos((.14f-shakeTime)*77) * shakeTime/.14f * Tuning.shake);

        // Hit-stop belongs to the striking action and its target, never to the room clock.
        public float Impact(Vector3 point,int damage,bool incoming=false,Contact kind=Contact.Light,
                            Vector3 direction=default,bool kill=false)
        {
            if(incoming) kind=Contact.Player;
            float duration=kind switch
            {
                Contact.Blade=>.011f, Contact.Reap=>.034f, Contact.Finisher=>.062f,
                Contact.Arrow=>.007f, Contact.Piercer=>.035f, Contact.Music=>.005f,
                Contact.Hazard=>0, Contact.Player=>.035f, _=>.03f
            };
            duration*=Tuning.impact;
            if(kind is Contact.Reap or Contact.Blade or Contact.Finisher or Contact.Light or Contact.Player)
                Player.FreezeStrike(duration);
            bool heavy=kill || incoming || damage>=28;
            if (kind!=Contact.Hazard)
            {
                float scale=heavy ? .17f : kind is Contact.Music or Contact.Arrow ? .028f : .065f;
                if (scale>=impulse.magnitude*shakeTime/.14f)
                {
                    Vector3 axis=Flat(direction).normalized;
                    if(axis==Vector3.zero) axis=Player.Aim;
                    impulse=new Vector3(axis.x,axis.z,0)*scale;
                    shakeTime=.14f;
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
                if(e.Life>0 && e.WindingUp && ++count>=2) return false;
            attackSpacing=actor.Boss ? .28f : .155f;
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
                float angle=Mathf.Min(30,15*strength);
                if(dot<Mathf.Cos(angle*Mathf.Deg2Rad) || Blocked(origin,offset)) continue;
                float score=(1-dot)*40+dist*.15f;
                if(score>=best) continue;
                best=score;
                extra=Mathf.Clamp(dist-reach-step+.1f,0,.46f);
                result=Vector3.Slerp(axis,offset/dist,Mathf.Clamp01(.7f*strength));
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
                float margin=enemy.Boss?.34f:.19f;
                float pad=Mathf.Atan2(margin,distance)*Mathf.Rad2Deg;
                if(distance>radius+(pull ? 0 : margin) || Vector3.Angle(middle,v)>half+pad ||
                    (pull && Vector3.Dot(axis,v.normalized)<Mathf.Cos(Mathf.Abs(arc)*.5f*Mathf.Deg2Rad)) ||
                    room.Blocked(origin,v)) continue;
                hit.Add(enemy);
                player.ConfirmHit();
                enemy.Damage(damage,v.normalized*push,mark,false,kind);
                if(!mark && hit.Count==1) player.AddNote();
                if(pull && enemy.Life>0)
                {
                    var side=Vector3.Cross(Vector3.up,axis);
                    enemy.PullTo(origin+axis*(enemy.Boss?1.35f:1.08f)+side*Mathf.Clamp(Vector3.Dot(v,side)*.25f,-1,1));
                }
            }
        }
    }
}
