using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Balance;
using static Apollo.Combat.Blocks;
using static Apollo.Combat.Arm;

namespace Apollo.Combat
{
    internal enum Arm { Sword=4, Whip, Shield, Axe, Rings, Wheel, Spear, Staff, Fists, Hammer, Fans, Crossbow }

    internal sealed class ArsenalForm : WeaponForm
    {
        internal static readonly string[] Names={"弦月镰","长弓","双刀","里拉琴","大剑","蛇腹剑","剑盾","巨斧",
            "双环刃","轮刃","长枪","三节棍","拳套","战锤","战扇","机械弩"};
        static readonly string[] skills={"日陨 · 蓄力裂波","蛇缚 · 束缚目标","日轮守护 · 按住格挡","断岳 · 蓄力破韧",
            "双日回归 · 双环折返","烈日碾压 · 按住旋切","贯星 · 松手突刺","风暴领域 · 拦截飞弹",
            "百烈 · 按住连打","大地崩裂 · 震地","逆风 · 反射飞弹","流星骤雨 · 松手指定"};
        public readonly Arm arm;
        readonly ArsenalMove[] moves;
        public ArsenalForm(int model) { arm=(Arm)model; moves=GameData.Moves(model); }
        public override int Model=>(int)arm;
        public override string Name=>Names[Model];
        public string Skill=>skills[Model-4];
        public override bool Chargeable=>arm is Sword or Axe or Spear or Crossbow;
        public override float AssistRange=>arm is Crossbow or Rings or Whip ? 0 : moves[0].reach;
        public override float MoveFactor=>arm is Wheel or Shield ? .4f : .6f;
        public ArsenalMove Get(Strike type,int stage)=>moves[type==Strike.Morph?5:type==Strike.Special?4:Mathf.Clamp(stage-1,0,3)];
        protected override ActionSpec ActionFor(Strike type,int stage)=>Get(type,stage);
        public override void Impact(ApolloPlayer h,Strike kind,int stage)=>h.StartArsenal(this,Get(kind,stage));
    }

    public sealed partial class ApolloPlayer
    {
        public int Energy {get;private set;}
        public int Spin {get;private set;}
        public float CounterTime {get;private set;}
        public string Resource => Equipped switch
        {
            Weapon.Dawn when CounterTime>0 => "  反击 "+CounterTime.ToString("0.0"),
            Weapon.Titan => "  蓄能 "+Energy+"/5",
            Weapon.Helios => "  转速 "+Spin+"/3",
            Weapon.Lyre => "  音符 "+Notes,
            _=>""
        };
        float spinLife,elapsed,nextBeat,holdCharge,guardTime;
        int beat,fistContacts;
        bool holding,guardUsed;
        bool guardingHit;
        internal bool Guarding=>Form.Model==6 && Phase==AttackPhase.Active && Special;
        Vector3 pointer;
        CombatEnemy bound;
        ArsenalMove moveSpec;
        Arm arm;
        bool Special=>Action==Strike.Special;
        bool Morphing=>Action==Strike.Morph;
        bool Channel=>Special && arm is Wheel or Fists or Shield;
        float ChargeLimit=>Form.Model switch {4=>GameData.Arms.charge,7=>GameData.Arms.axeCharge,_=>GameData.SunBow.chargeTime};
        internal void StartArsenal(ArsenalForm form,ArsenalMove spec)
        {
            arm=form.arm;
            moveSpec=spec;
            elapsed=guardTime=0;
            nextBeat=float.PositiveInfinity;
            beat=fistContacts=0;
            guardUsed=false;
            bound=null;
            holdCharge=Charge;
            if(arm==Shield && Special) return;
            if(arm==Crossbow && Special)
            {
                var point=RainPoint();
                Room.Ring(point,GameData.Arms.rainRadius,Purple,GameData.Arms.rainDelay);
                Room.ScheduleStrike(point,GameData.Arms.rainRadius,ScaleDamage(spec.damage),LastAttack,3,GameData.Arms.rainDelay);
                return;
            }
            if((arm is Rings or Wheel) && (Stage==4 || (arm==Rings && (Special || Morphing))))
            {
                LaunchDiscs(arm==Wheel,spec.reach,ScaleDamage(spec.damage),Morphing);
                return;
            }
            if(arm==Whip && Special) bound=Nearest(spec.reach,Mathf.Abs(spec.arc));
            nextBeat=0;
            Beat();
        }

        Vector3 RainPoint()
        {
            var origin=transform.position;
            float max=((ArsenalForm)Form).Get(Strike.Special,0).reach;
            var delta=Vector3.ClampMagnitude(pointer,max);
            if(Physics.Raycast(origin+Vector3.up*.8f,delta.normalized,out var obstacle,delta.magnitude,CombatRoom.Walls))
                delta=delta.normalized*Mathf.Max(0,obstacle.distance-.1f);
            return origin+delta;
        }

        CombatEnemy Nearest(float range,float angle)
        {
            CombatEnemy closest=null;
            foreach(var e in Room.Enemies)
            {
                if(!e.Targetable) continue;
                var v=Flat(e.transform.position-transform.position);
                if(v.magnitude>range || Vector3.Angle(Aim,v)>angle*.5f || Room.Blocked(transform.position,v)) continue;
                range=v.magnitude; closest=e;
            }
            return closest;
        }

        void TickArsenal(float dt)
        {
            elapsed+=dt;
            if(Channel && !holding && elapsed>.05f)
            {
                if(arm==Fists && beat<7) { beat=6; Beat(); }
                timer=Mathf.Min(timer,dt);
                return;
            }
            if(arm==Shield && Special)
            {
                guardTime+=dt;
                if(holding) timer+=dt;
                return;
            }
            while(elapsed>=nextBeat) Beat();
        }

        // Each action owns its pulse schedule. Interrupted actions cannot leak unfinished hits.
        void Beat()
        {
            int i=beat++;
            float at=nextBeat;
            nextBeat=float.PositiveInfinity;
            void Repeat(int count,float period){ if(beat<count) nextBeat=at+period; }
            var spec=moveSpec;
            float reach=spec.reach,arc=Mathf.Abs(spec.arc);
            int amount=spec.damage;
            var origin=transform.position;
            var axis=Aim;
            var cfg=GameData.Arms;
            bool strong=Stage==4 || Special || Morphing;
            bool breakHit=false;
            switch(arm)
            {
                case Sword:
                    if(Special) { amount+=Mathf.RoundToInt(amount*holdCharge); breakHit=holdCharge>.95f; }
                    if(Morphing)
                    {
                        Repeat(2,.26f);
                        if(i==0) reach=GameData.WhipBladeOne.reach;
                        else { arc=40; amount*=2; }
                    }
                    break;
                case Whip:
                    if(Special) Repeat(3,motion.active/3);
                    if(Stage==4) { Repeat(2,.19f); axis=Turn(Aim,i==0?-21:21); }
                    if(Morphing) Repeat(2,motion.active*.5f);
                    break;
                case Shield:
                    if(Stage==4 || Morphing)
                    {
                        Repeat(2,.13f);
                        if(Morphing && i==0) return;
                        if(i==1) { reach+=guardUsed?.7f:.32f; arc=32; }
                    }
                    break;
                case Axe:
                    if(Special) amount+=Mathf.RoundToInt(amount*holdCharge*.8f);
                    if(Morphing)
                    {
                        Repeat(2,.2f);
                        if(i==0) { reach=1.85f; arc=90; amount/=2; }
                    }
                    breakHit=!(Morphing && i==0);
                    break;
                case Rings:
                    if(Stage==3) Repeat(2,.07f);
                    break;
                case Wheel:
                    if(Special) Repeat(40,Mathf.Max(.12f,cfg.spinPeriod-Spin*.02f));
                    else if(Stage==3 || Morphing) Repeat(3,motion.active/3);
                    break;
                case Spear:
                    if(Stage==3) reach=GameData.SpearThree.reach;
                    break;
                case Staff:
                    if(Special) Repeat(4,motion.active/4);
                    else if(Stage>=3 || Morphing) Repeat(2,motion.active*.5f);
                    if(Morphing && i==0) { axis=-Aim; reach*=.78f; arc=200; }
                    break;
                case Fists:
                    if(Special) { Repeat(7,motion.active/7); if(i==6) amount*=2; }
                    if(Morphing) Repeat(2,.09f);
                    break;
                case Hammer:
                    amount=Mathf.RoundToInt(amount*(1+.12f*Energy));
                    if(Energy>=3) reach*=1.3f;
                    breakHit=true;
                    break;
                case Fans:
                    if(Stage==4 || Morphing) { Repeat(2,motion.active*.5f); axis=Turn(Aim,i==0?-32:32); }
                    break;
                case Crossbow:
                    int volley=Morphing?3:Stage==4?5:1;
                    if(Stage==2 || Stage==3) Repeat(Stage,.074f);
                    for(int j=0;j<volley;j++)
                        Room.Bolt(origin,Turn(axis,(j-(volley-1)*.5f)*12.5f),ScaleDamage(amount),reach,LastAttack);
                    return;
            }
            bool struck=false;
            bool axeBoost=arm==Axe && breakHit && CounterTime>0;
            if(axeBoost) amount=Mathf.RoundToInt(amount*1.4f);
            if(arm==Hammer && Special)
                Room.Ring(origin,reach*.5f,White,.105f);
            if(arc>=350) Room.Ring(origin,reach,Special?Ice:Gold,.14f);
            else if(arm==Sword && Special || arm==Spear && Special)
                for(int n=1;n<=9;n++)
                {
                    var delta=axis*(reach*n/9);
                    if(Room.Blocked(origin,delta)) break;
                    Room.Flash(origin+delta+Vector3.up*.28f,new Vector3(.18f,.45f,.18f),Gold,.12f);
                }
            foreach(var e in Room.Enemies)
            {
                if(!e.Targetable) continue;
                var delta=Flat(e.transform.position-origin);
                float dist=delta.magnitude,margin=e.Boss?.62f:.36f;
                if(dist>reach+margin || Room.Blocked(origin,delta)) continue;
                if(arm==Whip && Special)
                {
                    if(e!=bound) continue;
                    if(i==0 && !e.Boss) e.Stun(cfg.bind);
                    Room.Ring(e.transform.position,.65f,Purple,.16f);
                }
                else if(Vector3.Angle(axis,delta)>arc*.5f+Mathf.Atan2(margin,dist)*Mathf.Rad2Deg) continue;
                if(arm==Whip && Morphing && (dist>reach*.55f)!=(i==1)) continue;
                bool tip=arm==Spear && Special && dist>=reach-cfg.tip;
                int damage=ScaleDamage(tip?Mathf.RoundToInt(amount*cfg.tipBonus):amount);
                float force=strong?cfg.shove:.13f;
                if(!float.IsPositiveInfinity(nextBeat) || (arm==Whip && Special)) force=.035f;
                if(arm==Fans && Special) force=1.9f;
                if(tip) Room.Ring(e.transform.position,.54f,Ice);
                var direction=Vector3.Lerp(delta.normalized,Turn(axis,Mathf.Sign(spec.arc)*52),arc>=100 && arc<350?.36f:0).normalized;
                e.Damage(damage,direction*force,contact:strong?Contact.Finisher:Contact.Blade,attack:LastAttack,
                    strain:axeBoost?cfg.breakPower*1.5f:breakHit || (arm==Whip && Special && e.Boss)?cfg.breakPower:1);
                if(arm==Hammer && Special && !e.Boss && e.Life>0) e.Launch();
                struck=true;
            }
            if(!struck) return;
            ConfirmHit();
            if(axeBoost) CounterTime=0;
            if(arm==Fists)
            {
                fistContacts++;
                if(Special?fistContacts%2==0:!Morphing || fistContacts==1) Energy=Mathf.Min(5,Energy+1);
            }
            if(arm==Wheel) AccelerateWheel();
            if(arm==Hammer)
            {
                if(Energy==5) Room.ScheduleStrike(origin,reach,ScaleDamage(spec.damage),LastAttack,1,cfg.quakeDelay);
                Energy=0;
            }
        }

        void AccelerateWheel(){Spin=Mathf.Min(3,Spin+1);spinLife=GameData.Arms.spinDecay;}

        bool BlockAttack(ref int damage,Vector3 incoming)
        {
            if(Form.Model!=6 || Phase!=AttackPhase.Active || arm!=Shield || incoming.sqrMagnitude<.001f ||
                Vector3.Dot(Aim,-Flat(incoming).normalized)<.5f) return false;
            if(Morphing && elapsed<=.117f && !guardUsed) guardUsed=true;
            else if(Special)
            {
                if(guardUsed || guardTime>GameData.Arms.parry)
                {
                    damage=Mathf.CeilToInt(damage*GameData.Arms.guard);
                    guardingHit=true;
                    return false;
                }
                guardUsed=true;
                CounterTime=GameData.Arms.counter;
            }
            else return false;
            Room.Ring(transform.position,1.22f,Ice);
            Room.Report(CombatEventKind.Counter);
            if(Special && Nearest(moveSpec.reach,120) is CombatEnemy e)
                e.Damage(ScaleDamage(moveSpec.damage),Aim*.3f,contact:Contact.Finisher,attack:LastAttack);
            return true;
        }

        internal bool Deflect(Vector3 delta)
        {
            return Phase==AttackPhase.Active && Special && Form is ArsenalForm &&
                (arm==Staff || arm==Fans && Vector3.Angle(delta,Aim)<=72) && delta.magnitude<=moveSpec.reach;
        }
        internal bool Reflecting=>arm==Fans;
    }
}
