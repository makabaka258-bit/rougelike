using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public enum Strike { Normal, Special, Morph, Dash }
    public readonly struct Motion
    {
        public readonly float windup, active, recovery, arc, step;
        public Motion(float windup, float active, float recovery, float arc = 0, float step = 0)
        {
            this.windup = windup; this.active = active; this.recovery = recovery;
            this.arc = arc; this.step = step;
        }
    }

    // Morph belongs to the destination form. Impact fires once, never per rendered frame.
    public interface IWeaponForm
    {
        string Name { get; }
        int Model { get; }
        bool Tracking { get; }
        bool Chargeable { get; }
        float MoveFactor { get; }
        float AssistRange { get; }
        Motion MotionFor(Strike kind, int stage);
        void Impact(ApolloPlayer hero, Strike kind, int stage);
    }

    public abstract class WeaponForm : IWeaponForm
    {
        public abstract string Name { get; }
        public abstract int Model { get; }
        public virtual bool Tracking => false;
        public virtual bool Chargeable => false;
        public virtual float MoveFactor => .6f;
        public virtual float AssistRange => 0;
        protected abstract ActionSpec ActionFor(Strike kind,int stage);
        public Motion MotionFor(Strike kind,int stage) => ActionFor(kind,stage).Motion;
        public abstract void Impact(ApolloPlayer hero, Strike kind, int stage);
    }

    public sealed class Scythe : WeaponForm
    {
        public override string Name => "弦月镰";
        public override int Model => 0;
        public static float Reach => GameData.Scythe.reach;
        public override float AssistRange => Reach;
        public override float MoveFactor => GameData.Scythe.move;
        protected override ActionSpec ActionFor(Strike kind,int stage) => kind switch
        {
            Strike.Special => GameData.ScytheSpecial, Strike.Morph => GameData.ScytheMorph, Strike.Dash => GameData.ScytheDash,
            _ => stage switch { 1=>GameData.ScytheFirst, 2=>GameData.ScytheSecond, 3=>GameData.ScytheThird, _=>GameData.ScytheFourth }
        };
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            bool pull = kind == Strike.Special;
            int damage = ((HitSpec)ActionFor(kind,stage)).damage;
            h.Sweep.Begin(Reach*(pull?GameData.Scythe.pullScale:1),h.ScaleDamage(damage),true,
                pull ? 0 : stage==4 ? GameData.Scythe.heavyPush : GameData.Scythe.push, MotionFor(kind,stage).arc,pull,
                stage==4 || kind==Strike.Morph ? Contact.Finisher : Contact.Reap);
        }
    }

    public sealed class SunBow : WeaponForm
    {
        public override string Name => "长弓";
        public override int Model => 1;
        public override bool Chargeable => true;
        public override float MoveFactor => GameData.SunBow.move;
        protected override ActionSpec ActionFor(Strike kind,int stage) => kind switch
        {
            Strike.Special => GameData.SunBowSpecial, Strike.Morph => GameData.SunBowMorph, Strike.Dash => GameData.SunBowDash,
            _ => stage switch { 1=>GameData.SunBowFirst, 2=>GameData.SunBowSecond, 3=>GameData.SunBowThird, _=>GameData.SunBowFourth }
        };
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            var origin = h.transform.position;
            if (kind == Strike.Special)
            {
                h.Room.Arrow(origin,h.Aim,h.ScaleDamage(GameData.SunBowSpecial.damage+Mathf.RoundToInt(GameData.SunBow.bonus*h.Charge)),true);
                return;
            }
            int count = ((VolleySpec)ActionFor(kind,stage)).count;
            int damage = ((HitSpec)ActionFor(kind,stage)).damage;
            for (int i=0;i<count;i++)
                h.Room.Arrow(origin,Turn(h.Aim,(i-(count-1)*.5f)*(kind==Strike.Morph?GameData.SunBow.morphAngle:GameData.SunBow.spread)),h.ScaleDamage(damage),false);
        }
    }

    public sealed class TwinBlades : WeaponForm
    {
        public override string Name => "双刀";
        public override int Model => 2;
        public override float MoveFactor => GameData.TwinBlades.move;
        public override float AssistRange => GameData.TwinBlades.reach;
        protected override ActionSpec ActionFor(Strike kind,int stage) => kind switch
        {
            Strike.Special => GameData.TwinBladesSpecial, Strike.Morph => GameData.TwinBladesMorph, Strike.Dash => GameData.TwinBladesDash,
            _ => stage switch { 1=>GameData.TwinBladesFirst, 2=>GameData.TwinBladesSecond, 3=>GameData.TwinBladesThird, _=>GameData.TwinBladesFourth }
        };
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            if (kind==Strike.Special) { h.StartRush(); return; }
            int damage = ((HitSpec)ActionFor(kind,stage)).damage;
            h.Sweep.Begin(GameData.TwinBlades.reach,h.ScaleDamage(damage),false,GameData.TwinBlades.push,MotionFor(kind,stage).arc,false,Contact.Blade);
        }
    }

    public sealed class Lyre : WeaponForm
    {
        public override string Name => "里拉琴";
        public override int Model => 3;
        public override bool Tracking => true;
        public override float MoveFactor => GameData.Lyre.move;
        protected override ActionSpec ActionFor(Strike kind,int stage) => kind switch
        {
            Strike.Special => GameData.LyreSpecial, Strike.Morph => GameData.LyreMorph, Strike.Dash => GameData.LyreDash,
            _ => stage switch { 1=>GameData.LyreFirst, 2=>GameData.LyreSecond, 3=>GameData.LyreThird, _=>GameData.LyreFourth }
        };
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            if (kind==Strike.Special) { h.Inspire(); return; }
            if (kind==Strike.Morph)
            {
                h.Room.Pulse(GameData.Lyre.radius+h.Notes*GameData.Lyre.bonusRadius,h.ScaleDamage(GameData.LyreMorph.damage+h.ConsumeNotes()*GameData.Lyre.morphBonus));
                return;
            }
            if (!h.Target) return;
            if (kind==Strike.Dash)
            {
                h.Room.Melody(h.transform.position,h.Target,h.ScaleDamage(GameData.LyreDash.damage));
                h.AddNote();
                return;
            }
            int damage = ((HitSpec)ActionFor(kind,stage)).damage+(stage==4?h.ConsumeNotes()*GameData.Lyre.noteBonus:0);
            h.Room.Melody(h.transform.position,h.Target,h.ScaleDamage(damage));
        }
    }
}
