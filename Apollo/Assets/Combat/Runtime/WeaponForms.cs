using UnityEngine;
using static Apollo.Combat.Blocks;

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
        protected virtual Motion Dash => new(.065f,.12f,.15f,155,.26f);
        protected abstract Motion[] Chain { get; }
        protected abstract Motion Special { get; }
        protected abstract Motion Morph { get; }
        public Motion MotionFor(Strike kind, int stage) =>
            kind == Strike.Special ? Special : kind == Strike.Morph ? Morph : kind==Strike.Dash ? Dash : Chain[stage-1];
        public abstract void Impact(ApolloPlayer hero, Strike kind, int stage);
    }

    public sealed class Scythe : WeaponForm
    {
        public override string Name => "弦月镰";
        public override int Model => 0;
        public const float Reach = 2.65f;
        public override float AssistRange => Reach;
        public override float MoveFactor => .52f;
        protected override Motion Dash => new(.07f,.145f,.18f,275,.35f);
        protected override Motion[] Chain { get; } = new Motion[] {
            new(.115f,.14f,.17f,160,.42f), new(.145f,.17f,.17f,-200,.58f),
            new(.17f,.21f,.18f,360,.68f), new(.265f,.16f,.33f,56,.93f)
        };
        protected override Motion Special => new(.34f,.23f,.46f,-174);
        protected override Motion Morph => new(.11f,.19f,.23f,300,.73f);
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            bool pull = kind == Strike.Special;
            int damage = pull ? 32 : kind==Strike.Dash ? 27 : kind == Strike.Morph ? 30 : stage switch {1=>24,2=>25,3=>28,_=>42};
            h.Sweep.Begin(Reach*(pull?2:1),h.ScaleDamage(damage),true,
                pull ? 0 : stage==4 ? 1.1f : .16f, MotionFor(kind,stage).arc,pull,
                stage==4 || kind==Strike.Morph ? Contact.Finisher : Contact.Reap);
        }
    }

    public sealed class SunBow : WeaponForm
    {
        public override string Name => "长弓";
        public override int Model => 1;
        public override bool Chargeable => true;
        public override float MoveFactor => .82f;
        protected override Motion Dash => new(.045f,.08f,.16f);
        protected override Motion[] Chain { get; } = new Motion[] {
            new(.1f,.08f,.16f), new(.12f,.08f,.17f), new(.16f,.09f,.22f), new(.21f,.1f,.32f)
        };
        protected override Motion Special => new(.06f,.13f,.48f);
        protected override Motion Morph => new(.1f,.14f,.27f,0,-.95f);
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            var origin = h.transform.position;
            if (kind == Strike.Special)
            {
                h.Room.Arrow(origin,h.Aim,h.ScaleDamage(35+Mathf.RoundToInt(105*h.Charge)),true);
                return;
            }
            int count = kind==Strike.Dash ? 2 : kind==Strike.Morph ? 3 : stage==2 ? 2 : stage==3 ? 3 : 1;
            int damage = kind==Strike.Dash ? 15 : kind==Strike.Morph ? 17 : stage switch {1=>18,2=>13,3=>11,_=>39};
            for (int i=0;i<count;i++)
                h.Room.Arrow(origin,Turn(h.Aim,(i-(count-1)*.5f)*(kind==Strike.Morph?14:6)),h.ScaleDamage(damage),false);
        }
    }

    public sealed class TwinBlades : WeaponForm
    {
        public override string Name => "双刀";
        public override int Model => 2;
        public override float MoveFactor => .74f;
        public override float AssistRange => 1.95f;
        protected override Motion Dash => new(.04f,.1f,.105f,-220,.64f);
        protected override Motion[] Chain { get; } = new Motion[] {
            new(.065f,.08f,.09f,105,.16f), new(.065f,.08f,.09f,-115,.17f),
            new(.095f,.1f,.11f,190,.32f), new(.155f,.19f,.24f,-360,.47f)
        };
        protected override Motion Special => new(.12f,.24f,.35f,360);
        protected override Motion Morph => new(.09f,.17f,.24f,-210,1.05f);
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            if (kind==Strike.Special) { h.StartRush(); return; }
            int damage = kind==Strike.Dash ? 23 : kind==Strike.Morph ? 31 : stage switch {1=>14,2=>15,3=>18,_=>29};
            h.Sweep.Begin(1.95f,h.ScaleDamage(damage),false,.1f,MotionFor(kind,stage).arc,false,Contact.Blade);
        }
    }

    public sealed class Lyre : WeaponForm
    {
        public override string Name => "里拉琴";
        public override int Model => 3;
        public override bool Tracking => true;
        public override float MoveFactor => .91f;
        protected override Motion Dash => new(.05f,.09f,.14f);
        protected override Motion[] Chain { get; } = new Motion[] {
            new(.12f,.11f,.18f), new(.13f,.11f,.17f), new(.16f,.11f,.19f), new(.22f,.15f,.32f)
        };
        protected override Motion Special => new(.18f,.11f,.24f);
        protected override Motion Morph => new(.11f,.17f,.28f);
        public override void Impact(ApolloPlayer h, Strike kind, int stage)
        {
            if (kind==Strike.Special) { h.Inspire(); return; }
            if (kind==Strike.Morph)
            {
                h.Room.Pulse(3+h.Notes*.65f,h.ScaleDamage(18+h.ConsumeNotes()*8));
                return;
            }
            if (!h.Target) return;
            if (kind==Strike.Dash)
            {
                h.Room.Melody(h.transform.position,h.Target,h.ScaleDamage(22));
                h.AddNote();
                return;
            }
            int damage = stage switch {1=>16,2=>19,3=>23,_=>34+h.ConsumeNotes()*6};
            h.Room.Melody(h.transform.position,h.Target,h.ScaleDamage(damage));
        }
    }
}
