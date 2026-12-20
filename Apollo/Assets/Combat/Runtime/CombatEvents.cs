using System;
using UnityEngine;

namespace Apollo.Combat
{
    public enum CombatEventKind { Attack, Transform, Dodge, Hit, Kill, Hurt, PowerCast, Counter }
    public enum DamageSource { Other, Weapon, Water, Counter }

    // A projectile retains the action that launched it, even after a weapon swap.
    public readonly struct AttackStamp
    {
        public readonly int id, stage, model;
        public readonly Weapon weapon;
        public readonly bool transformed;
        public readonly Strike strike;
        public readonly string name;

        internal AttackStamp(ApolloPlayer hero, int id)
        {
            this.id = id;
            weapon = hero.Equipped;
            transformed = hero.Transformed;
            model = hero.Form.Model;
            name = hero.Form.Name;
            strike = hero.Action;
            stage = hero.Stage;
        }
    }

    public readonly struct CombatEvent
    {
        public readonly CombatEventKind kind;
        public readonly string settlementId;
        public readonly float seconds;
        public readonly AttackStamp attack;
        public readonly DamageSource source;
        public readonly CombatEnemy target;
        public readonly int amount;
        public readonly Power? power;
        public readonly string form;

        internal CombatEvent(CombatRoom room, CombatEventKind kind, AttackStamp attack,
            DamageSource source, CombatEnemy target, int amount, Power? power)
        {
            this.kind = kind;
            settlementId = room.Current.settlementId;
            seconds = room.Elapsed;
            this.attack = attack;
            this.source = source;
            this.target = target;
            this.amount = amount;
            this.power = power;
            form = attack.id > 0 ? attack.name : room.Player.Form.Name;
        }
    }

    public sealed partial class CombatRoom
    {
        public float Elapsed { get; private set; }
        // Observers only. Use Resolved for settlement, never Hit/Kill.
        public event Action<CombatEvent> Observed;

        internal void Report(CombatEventKind kind, AttackStamp attack = default,
            DamageSource source = DamageSource.Other, CombatEnemy target = null,
            int amount = 0, Power? power = null)
        {
            if (Finished || Observed == null) return;
            // An optional display must never prevent damage, cleanup or settlement.
            try { Observed(new CombatEvent(this, kind, attack, source, target, amount, power)); }
            catch (Exception error) { Debug.LogException(error,this); }
        }
    }
}
