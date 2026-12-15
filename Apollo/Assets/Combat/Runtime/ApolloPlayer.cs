using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    public enum Blessing { None, Guard, Might, Tempo }
    public enum AttackPhase { Ready, Charging, Windup, Active, Recovery }

    [RequireComponent(typeof(CharacterController))]
    public sealed class ApolloPlayer : MonoBehaviour
    {
        public int Life { get; private set; }
        public Weapon Equipped { get; private set; }
        public bool Transformed { get; private set; }
        public int Notes { get; private set; }
        public int Stage { get; private set; }
        public float Charge => Mathf.Clamp01(charge / 1.6f);
        public float DashReady => Mathf.Clamp01(1 - dashCooldown / .68f);
        public bool Invulnerable => immunity > 0;
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public CombatRoom Room { get; private set; }
        public AttackPhase Phase { get; private set; }
        public Strike Action { get; private set; }
        public Blessing Buff { get; private set; }
        public float BuffTime { get; private set; }
        public float BuffCooldown { get; private set; }
        public float AttackSpeed => Buff==Blessing.Tempo ? 1.2f : 1;
        public CombatEnemy Target => selector.Selected;
        public Transform body;
        public Transform[] forms;
        public float speed = 5.9f;
        public IWeaponForm Form => pairs[Equipped][Transformed ? 1 : 0];
        readonly Dictionary<Weapon,IWeaponForm[]> pairs = new();
        readonly TargetSelector selector = new();
        readonly HashSet<CombatEnemy> rushed = new();
        CharacterController motor;
        Motion motion;
        float dashTime, dashCooldown, immunity, charge, trail, timer, chain, stagger, switchLock;
        float buffer, pendingMorph, pendingDodge, pendingSpecial;
        bool rushing;
        Vector3 dashDirection, push;

        public void Initialize(CombatRoom owner, Weapon weapon, int health, System.Action<ApolloPlayer> configure=null)
        {
            Room = owner;
            motor = GetComponent<CharacterController>();
            Life = Mathf.Clamp(health, 1, 100);
            Register(Weapon.Crescent,new Scythe(),new SunBow());
            Register(Weapon.Lyre,new TwinBlades(),new Lyre());
            configure?.Invoke(this);
            Equip(weapon);
        }

        public void Register(Weapon id,IWeaponForm first,IWeaponForm second) => pairs[id]=new[]{first,second};
        public int ScaleDamage(int value) => Mathf.RoundToInt(value * (Buff==Blessing.Might ? 1.15f : 1));
        public void AddNote() => Notes=Mathf.Min(5,Notes+1);
        public int ConsumeNotes() { int n=Notes; Notes=0; return n; }
        public void Inspire()
        {
            if (BuffCooldown > 0) return;
            Buff=(Blessing)Random.Range(1,4);
            BuffTime=15; BuffCooldown=20;
            Room.Ring(transform.position,1.5f,Purple);
        }
        public void TickBuff(float dt)
        {
            BuffTime=Mathf.Max(0,BuffTime-dt);
            BuffCooldown=Mathf.Max(0,BuffCooldown-dt);
            if (BuffTime<=0) Buff=Blessing.None;
        }

        public void Equip(Weapon weapon)
        {
            ResetAction();
            Equipped=weapon;
            Transformed=false;
            Notes=0;
            ShowForm();
        }
        void ShowForm()
        {
            selector.Clear();
            for(int i=0;i<forms.Length;i++) forms[i].gameObject.SetActive(i==Form.Model);
        }
        void ResetAction()
        {
            EndRush();
            Phase=AttackPhase.Ready;
            buffer=pendingMorph=pendingSpecial=pendingDodge=charge=chain=0;
            Stage=0;
        }

        public bool TransformWeapon()
        {
            if (switchLock>0 || dashTime>0 || stagger>0 ||
                Phase==AttackPhase.Windup || Phase==AttackPhase.Active ||
                (Phase==AttackPhase.Recovery && Action!=Strike.Normal)) return false;
            bool slash = Stage>0 && chain>0;
            ResetAction();
            switchLock=.28f;
            Transformed=!Transformed;
            ShowForm();
            Room.Ring(transform.position,.86f,Gold);
            if (slash) Begin(Strike.Morph);
            return true;
        }

        public void Hit(int damage, Vector3 direction=default)
        {
            if (Invulnerable || Room.Finished || Life<=0) return;
            Life=Mathf.Max(0,Life-Mathf.RoundToInt(damage*(Buff==Blessing.Guard ? .9f : 1)));
            immunity=.62f;
            stagger=.14f;
            push=Flat(direction).normalized*.52f;
            ResetAction();
            Room.Impact(transform.position,damage,true);
            Room.Ring(transform.position,.72f,Rose);
        }

        void Begin(Strike type)
        {
            Action=type;
            Stage=type==Strike.Normal ? (chain>0 ? Stage%4+1 : 1) : 0;
            chain=buffer=0;
            motion=Form.MotionFor(type,Stage);
            Phase=AttackPhase.Windup;
            timer=motion.windup;
        }

        public void StartRush()
        {
            rushing=true;
            rushed.Clear();
            foreach(var enemy in Room.Enemies)
                if(enemy.Life>0) Physics.IgnoreCollision(motor,enemy.GetComponent<CharacterController>(),true);
        }
        void EndRush()
        {
            if(!rushing) return;
            foreach(var enemy in Room.Enemies)
                if(enemy.Life>0) Physics.IgnoreCollision(motor,enemy.GetComponent<CharacterController>(),false);
            rushing=false;
        }
        void RushStep(float dt)
        {
            Vector3 start=transform.position;
            motor.Move(Aim*(6*dt/motion.active));
            Room.Constrain(transform,motor.radius);
            Vector3 path=Flat(transform.position-start);
            foreach(var e in Room.Enemies)
            {
                if(e.Life<=0 || rushed.Contains(e)) continue;
                var v=Flat(e.transform.position-start);
                float t=Mathf.Clamp01(Vector3.Dot(v,path)/Mathf.Max(.0001f,path.sqrMagnitude));
                if ((v-path*t).sqrMagnitude>1.05f || Room.Blocked(start,v)) continue;
                rushed.Add(e);
                e.Damage(ScaleDamage(38),Turn(Aim,90)*.45f);
                AddNote();
            }
            Room.Flash(start+Vector3.up*.6f,new Vector3(.76f,.12f,.75f),Ice,.1f);
        }

        // Record transient input while hit-stop is holding simulation.
        public void Buffer(CombatInput input)
        {
            if(input.morph) pendingMorph=.29f;
            if(input.dodge) pendingDodge=.15f;
            if(input.specialDown) pendingSpecial=.2f;
            if(input.attack) buffer=.13f;
        }
        public void Tick(float dt, CombatInput input)
        {
            Buffer(input);
            dashCooldown-=dt; immunity-=dt; switchLock-=dt;
            if(Phase==AttackPhase.Ready && (chain-=dt)<=0) Stage=0;
            if(Form.Tracking) selector.Update(Room,transform.position,input.aim,input.cycle);
            if(Phase!=AttackPhase.Windup && Phase!=AttackPhase.Active && input.aim.sqrMagnitude>.001f)
                Aim=Flat(input.aim).normalized;
            if(stagger>0)
            {
                motor.Move(push*Mathf.Min(1,dt/stagger));
                push*=Mathf.Max(0,1-dt/stagger);
                stagger-=dt;
            }
            else
            {
                if(pendingDodge>0 && dashCooldown<=0 && Phase!=AttackPhase.Windup && Phase!=AttackPhase.Active)
                {
                    ResetAction();
                    dashDirection=input.move.sqrMagnitude>.01f ? input.move.normalized : Aim;
                    dashTime=.155f; dashCooldown=.68f; immunity=Mathf.Max(immunity,.225f); trail=0;
                }
                if(dashTime>0)
                {
                    motor.Move(dashDirection*(21*Mathf.Min(dt,dashTime)));
                    dashTime-=dt;
                    if((trail-=dt)<=0)
                    {
                        Room.Flash(transform.position+Vector3.up*.35f,Vector3.one*.53f,Ice,.13f);
                        trail=.03f;
                    }
                }
                else
                {
                    float factor=Phase==AttackPhase.Ready ? 1 : Phase==AttackPhase.Charging ? .62f : .48f;
                    if(!rushing) motor.Move(Vector3.ClampMagnitude(input.move,1)*(speed*dt*factor));
                    if(pendingMorph>0) TransformWeapon();
                    if(Phase==AttackPhase.Ready)
                    {
                        if(pendingSpecial>0 && !(Form is Lyre && BuffCooldown>0))
                        {
                            pendingSpecial=chain=0;
                            Stage=0;
                            if(Form.Chargeable) Phase=AttackPhase.Charging;
                            else Begin(Strike.Special);
                        }
                        else if(buffer>0 && (!Form.Tracking || Target)) Begin(Strike.Normal);
                    }
                    if(Phase==AttackPhase.Charging)
                    {
                        charge+=dt;
                        if(input.specialUp || !input.special) Begin(Strike.Special);
                    }
                    AdvanceMotion(dt*AttackSpeed);
                }
            }
            pendingDodge-=dt; pendingMorph-=dt; pendingSpecial-=dt; buffer-=dt;
            Room.Constrain(transform,motor.radius);
            Animate(input.move);
        }

        void AdvanceMotion(float remaining)
        {
            while(remaining>0 && Phase!=AttackPhase.Ready && Phase!=AttackPhase.Charging)
            {
                float used=Mathf.Min(timer,remaining);
                if(Phase==AttackPhase.Active && rushing) RushStep(used);
                if(Phase==AttackPhase.Windup && motion.step!=0) motor.Move(Aim*(motion.step*used/motion.windup));
                timer-=used; remaining-=used;
                if(timer>.00001f) break;
                if(Phase==AttackPhase.Windup)
                {
                    Phase=AttackPhase.Active;
                    timer=motion.active;
                    Form.Impact(this,Action,Stage);
                    charge=0;
                    if(Action==Strike.Normal) chain=.56f;
                }
                else if(Phase==AttackPhase.Active)
                {
                    EndRush();
                    Phase=AttackPhase.Recovery;
                    timer=motion.recovery;
                }
                else Phase=AttackPhase.Ready;
            }
        }

        void Animate(Vector3 move)
        {
            transform.rotation=Quaternion.LookRotation(Aim);
            float wind=Phase==AttackPhase.Windup ? 1-timer/motion.windup : 0;
            float swing=Phase==AttackPhase.Active ? 1-timer/motion.active : 0;
            float recover=Phase==AttackPhase.Recovery ? timer/motion.recovery : 0;
            float pose=Phase==AttackPhase.Active ? 2*swing-1 : recover-wind;
            float arc=motion.arc*pose*.5f;
            bool slam=Form is Scythe && Stage==4;
            float pitch=slam ? pose*58 : motion.arc==0 ? pose*19 : 0;
            float lean=stagger>0 ? -23 : dashTime>0 ? 24 : pose*13;
            body.localRotation=Quaternion.Euler(lean,arc*.48f,0);
            body.localPosition=Vector3.up*(move.sqrMagnitude>0 ? .06f*Mathf.Abs(Mathf.Sin(Time.time*12)) : 0);
            var model=forms[Form.Model];
            model.localRotation=Quaternion.Euler(pitch,arc,Form is TwinBlades ? pose*30 : 0);
            if (Phase==AttackPhase.Active && motion.arc!=0 && !rushing)
            {
                float radius=Form is Scythe ? (Action==Strike.Special?5.3f:2.65f) : 1.95f;
                var direction=Turn(Aim,arc);
                if(!Room.Blocked(transform.position,direction*radius))
                    Room.Flash(transform.position+direction*radius+Vector3.up*(slam?1.65f-1.52f*swing:.84f),
                        Vector3.one*.18f,Action==Strike.Morph?Purple:Form is Scythe?Gold:Ice,.08f);
            }
            model.localPosition=new Vector3(0,.9f,(-Charge*.34f)+pose*.18f);
            float stretch=Form is Scythe && Action==Strike.Special ? 1.95f : .45f;
            float envelope=Phase==AttackPhase.Active ? 1 : Mathf.Max(wind,recover);
            model.localScale=Vector3.one*(1+Charge*.35f+Mathf.Max(0,switchLock)*.6f+stretch*envelope);
        }
    }
}
