using System;
using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class CombatRoom
    {
        sealed class Pool
        {
            public Vector3 center;
            public Transform surface;
            public float fog, clean;
        }
        readonly List<Pool> pools = new();
        float tick;
        public int FogCount => pools.FindAll(p => p.fog > 0).Count;
        public bool Split { get; private set; }
        static void CheckPowers(Power[] list)
        {
            if (list == null || list.Length > 3 || new HashSet<Power>(list).Count != list.Length)
                throw new ArgumentException("Expected up to three distinct powers.");
        }
        public void SetPowers(Power[] list)
        {
            CheckPowers(list);
            Current.powers = (Power[])list.Clone();
            Array.Clear(cooldown, 0, 3);
        }
        void PrepareWater(Vector3[] centers)
        {
            pools.Clear();
            tick = 0;
            Split = false;
            foreach (var center in centers)
            {
                var t = Box(actors, stone, Hex("25607B"), Vector3.zero, new Vector3(1.95f,.025f,1.95f));
                t.position = center + Vector3.up * .028f;
                pools.Add(new Pool { surface = t, center = center });
            }
        }
        // The laboratory uses a single channel crossing x = 0.
        public void ToggleChannel()
        {
            Split = !Split;
            foreach (var p in pools)
                if (Mathf.Abs(p.center.x) < .01f)
                {
                    p.surface.gameObject.SetActive(!Split);
                    p.clean = p.fog = 0;
                }
        }
        Pool At(Vector3 v) => pools.Find(p => p.surface.gameObject.activeSelf &&
            Mathf.Abs(v.x - p.center.x) <= 1 && Mathf.Abs(v.z - p.center.z) <= 1);
        bool IsSafe(Vector3 v) => At(v)?.clean > 0;

        public bool Cast(int slot, Vector3 at)
        {
            if (Finished || slot < 0 || slot >= Current.powers.Length || cooldown[slot] > 0) return false;
            if (Duel != null && Current.powers[slot] == Power.Harmony && Duel.Boss.Life > 0)
                return Duel.Reply();
            var source = At(at);
            if (source == null) return false;
            switch (Current.powers[slot])
            {
                case Power.Plague:
                    if (source.clean > 0) return false;
                    source.fog = GameData.Water.fogTime;
                    break;
                case Power.Harmony:
                    if (source.fog <= 0) return false;
                    var visited = new HashSet<Pool> { source };
                    var pending = new Queue<Pool>();
                    pending.Enqueue(source);
                    while (pending.Count > 0)
                    {
                        var p = pending.Dequeue();
                        foreach (var next in pools)
                            if (next.surface.gameObject.activeSelf && next.clean <= 0 &&
                                (next.center - p.center).sqrMagnitude <= 4.01f && visited.Add(next))
                            {
                                next.fog = source.fog;
                                pending.Enqueue(next);
                            }
                    }
                    break;
                case Power.Purify:
                    source.fog = 0;
                    source.clean = GameData.Water.cleanTime;
                    break;
            }
            Sound.Manager.Play(Current.powers[slot] switch
            {
                Power.Plague=>Audio.SoundId.Plague,Power.Harmony=>Audio.SoundId.Harmony,
                _=>Audio.SoundId.Purify
            });
            cooldown[slot] = Current.powers[slot] switch
            {
                Power.Plague => GameData.Water.plagueCd,
                Power.Harmony => GameData.Water.harmonyCd,
                _ => GameData.Water.purifyCd
            };
            Report(CombatEventKind.PowerCast,power:Current.powers[slot]);
            Ring(source.center, .95f, White);
            return true;
        }
        void TickWater(float dt)
        {
            foreach (var p in pools)
            {
                p.fog -= dt;
                p.clean -= dt;
                Paint(p.surface, p.clean > 0 ? Ice : p.fog > 0 ? Purple : Hex("25607B"));
            }
            tick -= dt;
            if (tick > 0) return;
            tick = GameData.Water.interval;
            foreach (var e in enemies)
                if (e.Life > 0 && At(e.transform.position)?.fog > 0) e.Damage(GameData.Water.damage, Vector3.zero,false,false,Contact.Hazard,source:DamageSource.Water);
        }
    }
}
