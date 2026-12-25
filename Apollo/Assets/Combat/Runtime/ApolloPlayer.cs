using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public enum Blessing { None, Guard, Might, Tempo }
    public enum AttackPhase { Ready, Charging, Windup, Active, Recovery }

    [RequireComponent(typeof(CharacterController))]
    public sealed partial class ApolloPlayer : MonoBehaviour
    {
        public int Life { get; private set; }
        public AttackStamp LastAttack { get; private set; }
        public Weapon Equipped { get; private set; }
        public bool Transformed { get; private set; }
        public int Notes { get; private set; }
        public int Stage { get; private set; }
        public float Charge => Mathf.Clamp01(charge / ChargeLimit);
        public int Charges { get; private set; }
        public float DashReady => Mathf.Clamp01(1 - dashCooldown / Room.Tuning.recharge);
        public bool Dashing => dashTime > 0;
        public float StopRemaining { get; private set; }
        public MeleeSweep Sweep { get; }=new();
        public Vector3 Movement => movement;
        static float DashDuration=>GameData.Hero.dashTime;
        bool hitConfirmed, wasHeld, stopped, phasing;
        float dashLink, assistStep;
        float stepProgress;
        Vector3 movement, bufferedDirection;
        public void ConfirmHit() => hitConfirmed=true;
        public void FreezeStrike(float duration)
        {
            if(stopped || duration<=0) return;
            stopped=true;
            StopRemaining=duration;
        }
        public bool Invulnerable => immunity > 0;
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public CombatRoom Room { get; private set; }
        public AttackPhase Phase { get; private set; }
        public Strike Action { get; private set; }
        public Blessing Buff { get; private set; }
        public float BuffTime { get; private set; }
        public float BuffCooldown { get; private set; }
        public float AttackSpeed => Room.Tuning.attackRate*(Buff==Blessing.Tempo ? GameData.Lyre.tempo : 1);
        public CombatEnemy Target => selector.Selected;
        public Transform body;
        public Transform[] forms;
        public float speed { get; private set; }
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
            speed=GameData.Hero.baseSpeed;
            stepProgress=.8f;
            Charges=GameData.Hero.charges;
            motor = GetComponent<CharacterController>();
            Life = Mathf.Clamp(health, 1, GameData.Hero.maxHealth);
            Register(Weapon.Crescent,new Scythe(),new SunBow());
            Register(Weapon.Lyre,new TwinBlades(),new Lyre());
            for(int i=2;i<8;i++) Register((Weapon)i,new ArsenalForm(i*2),new ArsenalForm(i*2+1));
            System.Array.Resize(ref forms,16);
            configure?.Invoke(this);
            Equip(weapon);
        }

        public void Register(Weapon id,IWeaponForm first,IWeaponForm second) => pairs[id]=new[]{first,second};
        public int ScaleDamage(int value)
        {
            float factor=Buff==Blessing.Might ? GameData.Lyre.might : 1;
#if UNITY_EDITOR || DEBUG
            factor*=Room.Tools?.DamageScale ?? 1f;
#endif
            return Mathf.RoundToInt(value*factor);
        }
        public void AddNote() => Notes=Mathf.Min(GameData.Lyre.notes,Notes+1);
        public int ConsumeNotes() { int n=Notes; Notes=0; return n; }
        public void Inspire()
        {
            if (BuffCooldown > 0) return;
            Buff=(Blessing)Random.Range(1,4);
            BuffTime=GameData.Lyre.duration; BuffCooldown=GameData.Lyre.cooldown;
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
            ClearDiscs();
            CounterTime=0;
            Energy=Spin=0;
            Equipped=weapon;
            Transformed=false;
            Notes=0;
            ShowForm();
        }
        void ShowForm()
        {
            selector.Clear();
            if(Form is ArsenalForm && !forms[Form.Model]) BuildArm(Form.Model);
            for(int i=0;i<forms.Length;i++) if(forms[i]) forms[i].gameObject.SetActive(i==Form.Model && Flying==0);
        }
        void ResetAction()
        {
            EndRush();
            queuedSlash=false;
            CancelUnlatchedForm();
            Sweep.Clear();
            StopRemaining=0;
            hitConfirmed=false;
            dashLink=0;
            Phase=AttackPhase.Ready;
            buffer=pendingMorph=pendingSpecial=pendingDodge=charge=chain=0;
            Stage=0;
        }

        public bool TransformWeapon()
        {
            if (switchLock>0 || dashTime>0 || stagger>0 ||
                Phase==AttackPhase.Windup || (Phase==AttackPhase.Active && !(hitConfirmed && Action==Strike.Normal)) ||
                (Phase==AttackPhase.Recovery && Action!=Strike.Normal)) return false;
            bool slash = Stage>0 && chain>0;
            if(Flying>0)
            {
                recalling=true;
                queuedSlash|=slash;
                pendingMorph=GameData.Input.morph;
                return false;
            }
            ResetAction();
            switchLock=GameData.Hero.switchLock;
            Transformed=!Transformed;
            if(!slash || Form.Model<4) Room.Sound.Play(Cue.Morph);
            else Room.Sound.WeaponAction(Form.Model,Strike.Morph,0);
            ShowForm();
            Room.Ring(transform.position,.86f,Gold);
            Room.Report(CombatEventKind.Transform);
            if(Form.Model!=9) Spin=0;
            if (slash)
            {
                Begin(Strike.Morph);
                if(Form is ArsenalForm) StartLatch();
            }
            return true;
        }

        public void Hit(int damage, Vector3 direction=default,bool blockable=true)
        {
            if (damage<=0 || Invulnerable || Room.Finished || Life<=0 || Room.Player!=this) return;
#if UNITY_EDITOR || DEBUG
            if(Room.Tools?.Immortal==true) return;
#endif
            guardingHit=false;
            if(blockable && BlockAttack(ref damage,direction)) return;
            int before=Life;
            Life=Mathf.Max(0,Life-Mathf.RoundToInt(damage*(Buff==Blessing.Guard ? GameData.Lyre.guard : 1)));
            if(before>Life) Room.Report(CombatEventKind.Hurt,amount:before-Life);
            if(Life>0) Room.Sound.Manager.Play(Audio.SoundId.VoiceHurt);
            immunity=GameData.Hero.hitGrace;
            if(guardingHit && Life>0)
            {
                Room.Ring(transform.position,.9f,Ice);
                Room.Impact(transform.position,damage,true,Contact.Player,direction);
                return;
            }
            stagger=GameData.Hero.hurtStun;
            push=Flat(direction).normalized*GameData.Hero.knockback;
            ResetAction();
            stopped=false;
            Room.Impact(transform.position,damage,true,Contact.Player,direction);
            Room.Ring(transform.position,.72f,Rose);
        }

        void Begin(Strike type,bool stick=false)
        {
            Action=type;
            Stage=type==Strike.Normal ? (chain>0 ? Stage%4+1 : 1) : 0;
            chain=buffer=0;
            var raw=Form.MotionFor(type,Stage);
            motion=new Motion(raw.windup*Room.Tuning.startup,raw.active,raw.recovery*Room.Tuning.recovery,raw.arc,raw.step);
            StopRemaining=assistStep=0;
            hitConfirmed=stopped=false;
            Sweep.Clear();
            if(type==Strike.Normal || type==Strike.Dash)
                Aim=Room.Assist(transform.position,Aim,Form.AssistRange,motion.step,
                    stick?Room.Tuning.stickAssist:Room.Tuning.aimAssist,out assistStep);
            Phase=AttackPhase.Windup;
            timer=motion.windup;
        }

        void PhaseEnemies(bool value)
        {
            if(value==phasing) return;
            phasing=value;
            foreach(var enemy in Room.Enemies)
                if(enemy.Targetable && enemy.Kind!=EnemyKind.Coral && enemy.Kind!=EnemyKind.Bubble)
                    Physics.IgnoreCollision(motor,enemy.GetComponent<CharacterController>(),value);
        }
        public void StartRush()
        {
            rushing=true;
            rushed.Clear();
            PhaseEnemies(true);
        }
        void EndRush()
        {
            rushing=false;
            if(!Dashing) PhaseEnemies(false);
        }
        void RushStep(float dt)
        {
            Vector3 start=transform.position;
            motor.Move(Aim*(GameData.TwinBlades.rushDistance*dt/motion.active));
            Room.Constrain(transform,motor.radius);
            Vector3 path=Flat(transform.position-start);
            foreach(var e in Room.Enemies)
            {
                if(!e.Targetable || rushed.Contains(e)) continue;
                var v=Flat(e.transform.position-start);
                float t=Mathf.Clamp01(Vector3.Dot(v,path)/Mathf.Max(.0001f,path.sqrMagnitude));
                if ((v-path*t).sqrMagnitude>GameData.TwinBlades.rushRadiusSq || Room.Blocked(start,v)) continue;
                rushed.Add(e);
                ConfirmHit();
                e.Damage(ScaleDamage(GameData.TwinBladesSpecial.damage),Turn(Aim,90)*GameData.TwinBlades.rushPush,false,false,Contact.Blade,LastAttack);
                AddNote();
            }
            Room.Flash(start+Vector3.up*.6f,new Vector3(.76f,.12f,.75f),Ice,.1f);
        }

        void Record(CombatInput input)
        {
            if(input.morph) pendingMorph=GameData.Input.morph;
            if(input.dodge)
            {
                pendingDodge=GameData.Input.dodge;
                bufferedDirection=input.move.sqrMagnitude>.01f ? input.move.normalized :
                    input.aim.sqrMagnitude>.001f ? input.aim.normalized : Aim;
            }
            if(input.specialDown) pendingSpecial=GameData.Input.special;
            // Only a fresh press is queued. Sustained input is checked at the moment of execution.
            if(input.attackDown || (input.attack && !wasHeld)) buffer=GameData.Input.basic;
            wasHeld=input.attack;
        }

        bool CanDodge => Phase switch
        {
            AttackPhase.Windup => timer >= motion.windup*GameData.Input.cancel,
            AttackPhase.Active => hitConfirmed || (Form is ArsenalForm && Channel),
            _ => true
        };
        void StartDodge()
        {
            ResetAction();
            if(Charges==GameData.Hero.charges) dashCooldown=Room.Tuning.recharge;
            Charges--;
#if UNITY_EDITOR || DEBUG
            if(Room.Tools?.Endless==true) Charges=GameData.Hero.charges;
#endif
            movement=Vector3.zero;
            dashDirection=bufferedDirection;
            dashTime=DashDuration;
            immunity=Mathf.Max(immunity,Room.Tuning.immunity);
            PhaseEnemies(true);
            Room.Sound.Play(Cue.Dodge);
            Room.Report(CombatEventKind.Dodge);
            trail=0;
        }

        void Move(Vector3 input,bool walk,float dt)
        {
            if(rushing) return;
            if(Room.Duel?.Rooted == true) { movement=Vector3.zero; return; }
            input=Vector3.ClampMagnitude(input,1);
            var hero=GameData.Hero;
            if(walk) input*=hero.walkFactor;
            if(Vector3.Dot(input,movement)<0) movement=input;
            else movement=Vector3.MoveTowards(movement,input,dt*(input.sqrMagnitude>0?GameData.Hero.accelerate:GameData.Hero.brake));
            float factor=Phase==AttackPhase.Ready ? 1 : Phase==AttackPhase.Charging ? GameData.SunBow.chargingSpeed : Form.MoveFactor;
            if(Room.Duel?.Slowed==true) factor*=GameData.Bubbles.factor;
            Vector3 offset=movement*(speed*Room.Tuning.movement*dt*factor);
            if(offset.sqrMagnitude<.0000001f) return;
            // Project movement onto the wall tangent; CharacterController remains the final collision authority.
            if(Physics.SphereCast(transform.position+Vector3.up*.8f,motor.radius-.025f,offset.normalized,
                    out var wall,offset.magnitude+.028f,CombatRoom.Walls,QueryTriggerInteraction.Ignore) &&
                    wall.distance<.05f && Mathf.Abs(wall.normal.y)<.1f)
            {
                Vector3 tangent=Flat(Vector3.ProjectOnPlane(offset,wall.normal));
                if(tangent.sqrMagnitude>offset.sqrMagnitude*.04f) offset=tangent.normalized*offset.magnitude;
            }
            // Count only voluntary ground travel, excluding attack lunges, dodges and knockback.
            var before=transform.position;
            motor.Move(offset);
            if(input.sqrMagnitude==0) return;
            float distance=Flat(transform.position-before).magnitude;
            bool walking=input.magnitude*factor < (1+hero.walkFactor)*.5f;
            float stride=walking ? speed*hero.walkFactor*60/hero.walkSteps : speed*60/hero.runSteps;
            stepProgress+=distance/stride;
            if(stepProgress>=1)
            {
                stepProgress%=1;
                Room.Sound.Footstep(walking);
            }
        }

        public void Tick(float dt, CombatInput input)
        {
            Record(input);
            holding=input.special && !input.specialUp;
            pointer=Flat(input.aim);
            if(CounterTime>0) CounterTime=Mathf.Max(0,CounterTime-dt);
            if(Spin>0 && (spinLife-=dt)<=0) { Spin--;spinLife=GameData.Arms.spinDecay; }
            if(Flying>0)
            {
                if(recalling) pendingMorph=GameData.Input.morph;
                TickDiscs(dt);
            }
            if(Charges<GameData.Hero.charges && (dashCooldown-=dt)<=0)
            {
                Charges++;
                dashCooldown=Charges==GameData.Hero.charges ? 0 : Room.Tuning.recharge+dashCooldown;
            }
            immunity-=dt; switchLock-=dt; dashLink-=dt;
            if(Phase==AttackPhase.Ready && (chain-=dt)<=0) Stage=0;
            if(Form.Tracking) selector.Update(Room,transform.position,input.aim,input.cycle);
            if(input.aim.sqrMagnitude>.001f)
            {
                var desired=Flat(input.aim).normalized;
                if(Phase==AttackPhase.Active && Form.Model==6 && Action==Strike.Special) Aim=desired;
                else if(Phase==AttackPhase.Windup && timer>motion.windup*.25f)
                    Aim=Vector3.RotateTowards(Aim,desired,dt*GameData.Hero.turnRate,0);
                else if(Phase!=AttackPhase.Windup && Phase!=AttackPhase.Active) Aim=desired;
            }
            if(stagger>0)
            {
                motor.Move(push*Mathf.Min(1,dt/stagger));
                push*=Mathf.Max(0,1-dt/stagger);
                stagger-=dt;
                StopRemaining=0;
            }
            else
            {
                if(!Dashing && pendingDodge>0 && Charges>0 && CanDodge) StartDodge();
                if(Dashing)
                {
                    motor.Move(dashDirection*(Room.Tuning.dashLength*Mathf.Min(dt,dashTime)/DashDuration));
                    dashTime-=dt;
                    if((trail-=dt)<=0)
                    {
                        Room.Flash(transform.position+Vector3.up*.35f,Vector3.one*.53f,Ice,.13f);
                        trail=.03f;
                    }
                    if(!Dashing) { PhaseEnemies(false); dashLink=GameData.Input.dashFollow; }
                }
                else
                {
                    Move(input.move,input.walk,dt);
                    if(pendingMorph>0) TransformWeapon();
                    if(Phase==AttackPhase.Ready && Flying==0)
                    {
                        if(pendingSpecial>0 && !(Form is Lyre && BuffCooldown>0))
                        {
                            pendingSpecial=chain=dashLink=0;
                            Stage=0;
                            if(Form.Chargeable)
                            {
                                Phase=AttackPhase.Charging;
                                Action=Strike.Special;
                                if(Form is SunBow) Room.Sound.Play(Cue.Draw);
                            }
                            else Begin(Strike.Special);
                        }
                        else if((input.attack || buffer>0) && (!Form.Tracking || Target))
                        {
                            Begin(dashLink>0 ? Strike.Dash : Strike.Normal,input.stick);
                            dashLink=0;
                        }
                    }
                    if(Phase==AttackPhase.Charging)
                    {
                        bool full=Charge>=1;
                        charge+=dt;
                        if(!full && Charge>=1 && Form is SunBow) Room.Sound.Play(Cue.Full);
                        if(input.specialUp || !input.special) Begin(Strike.Special);
                    }
                    float held=Mathf.Min(StopRemaining,dt);
                    StopRemaining-=held;
                    AdvanceMotion((dt-held)*AttackSpeed);
                }
            }
            pendingDodge-=dt; pendingMorph-=dt; pendingSpecial-=dt; buffer-=dt;
            Room.Constrain(transform,motor.radius);
            Animate(movement);
        }

        void AdvanceMotion(float remaining)
        {
            while(remaining>0 && Phase!=AttackPhase.Ready && Phase!=AttackPhase.Charging)
            {
                float used=Mathf.Min(timer,remaining);
                if(Phase==AttackPhase.Active)
                {
                    if(rushing) RushStep(used);
                    else if(Form is ArsenalForm) TickArsenal(used);
                    else Sweep.Advance(this,1-timer/motion.active,1-(timer-used)/motion.active);
                }
                if(Phase==AttackPhase.Windup && motion.step+assistStep!=0) motor.Move(Aim*((motion.step+assistStep)*used/motion.windup));
                timer-=used; remaining-=used;
                if(timer>.00001f) break;
                if(Phase==AttackPhase.Windup)
                {
                    Phase=AttackPhase.Active;
                    CloseLatch();
                    timer=motion.active;
                    LastAttack=new AttackStamp(this,LastAttack.id+1);
                    Room.Report(CombatEventKind.Attack,LastAttack,DamageSource.Weapon);
                    if(Action!=Strike.Morph || Form.Model<4) Room.Sound.WeaponAction(Form.Model,Action,Stage);
                    Form.Impact(this,Action,Stage);
                    charge=0;
                    if(Action==Strike.Normal) chain=Room.Tuning.comboWindow;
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
            if(Form is ArsenalForm form) { PoseArm(model,form,pose,arc,swing,wind,recover);return; }
            model.localRotation=Quaternion.Euler(pitch,arc,Form is TwinBlades ? pose*30 : 0);
            if (Phase==AttackPhase.Active && motion.arc!=0 && !rushing)
            {
                float radius=Form is Scythe ? Scythe.Reach*(Action==Strike.Special?GameData.Scythe.pullScale:1) : GameData.TwinBlades.reach;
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
