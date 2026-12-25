#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using UnityEngine;

namespace Apollo.Combat
{
    public sealed partial class TrainingTools
    {
        public struct FormTotals
        {
            public int attacks, hits, damage, morphs, links, morphDamage;
        }

        // Totals are indexed by the form that originally launched the attack.
        readonly FormTotals[] totals = new FormTotals[ArsenalForm.Names.Length];
        readonly HashSet<CombatEnemy> normalTargets = new();
        int normalId, linkedId;
        public int Drill { get; private set; } = -1;
        bool compareWave;
        public int Dodges { get; private set; }
        public int Kills { get; private set; }
        public int Counters { get; private set; }
        public int Casts { get; private set; }
        public int CounterDamage { get; private set; }
        public int WaterDamage { get; private set; }
        public int Links { get; private set; }
        public string Baseline { get; private set; }
        public FormTotals Totals(int model) => totals[model];
        public bool PromptLink => normalTargets.Count>0 && Hero.LastAttack.id==normalId;
        public bool Passed => Drill>=0 && totals[Drill^1].links>0;

        public void ResetStats()
        {
            Seconds=0;
            Dealt=Taken=Dodges=Kills=Counters=Casts=CounterDamage=WaterDamage=Links=0;
            normalId=linkedId=0;
            normalTargets.Clear();
            System.Array.Clear(totals,0,totals.Length);
        }

        internal void BeginReview()
        {
            Drill=-1;
            compareWave=false;
            ResetStats();
        }

        void Observe(CombatEvent e)
        {
            var a=e.attack;
            switch(e.kind)
            {
                case CombatEventKind.Dodge: Dodges++; return;
                case CombatEventKind.Hurt: Taken+=e.amount; return;
                case CombatEventKind.Kill: Kills++; return;
                case CombatEventKind.Counter: Counters++; return;
                case CombatEventKind.PowerCast: Casts++; return;
                case CombatEventKind.Hit:
                    Dealt+=e.amount;
                    if(e.source==DamageSource.Counter) CounterDamage+=e.amount;
                    if(e.source==DamageSource.Water) WaterDamage+=e.amount;
                    break;
                case CombatEventKind.Attack:
                    if(a.strike==Strike.Normal)
                    {
                        normalId=a.id;
                        normalTargets.Clear();
                    }
                    break;
                default: return;
            }
            if(a.id==0 || a.model<0 || a.model>=totals.Length) return;
            ref var form=ref totals[a.model];
            if(e.kind==CombatEventKind.Attack)
            {
                form.attacks++;
                if(a.strike==Strike.Morph) form.morphs++;
                return;
            }
            form.hits++;
            form.damage+=e.amount;
            if(a.strike==Strike.Normal && a.id==normalId) normalTargets.Add(e.target);
            if(a.strike!=Strike.Morph) return;
            form.morphDamage+=e.amount;
            // The normal must land first. A volley or sweep can complete only one link.
            if(a.id!=linkedId && a.id==normalId+1 && normalTargets.Contains(e.target))
            {
                linkedId=a.id;
                form.links++;
                Links++;
            }
        }

        public void PracticeLink(int model)
        {
            if(model<0 || model>=totals.Length) return;
            hall.StartPractice(2);
            Room.ClearPracticeEnemies();
            Drill=model;
            Equip(model);
            Hero.Warp(Vector3.back*(model>=4?1.65f:2));
            Room.Spawn(EnemyKind.Pursuer,Vector3.zero);
            Physics.SyncTransforms();
            Note="单靶练习已就绪，关闭面板后左键命中再按 Q。R 重练，F3 返回浅水试验。";
        }

        public void CompareBoss(bool returned,bool equipped)
        {
            hall.TestBoss(returned,equipped);
            compareWave=true;
            Room.Duel.SetOpeningWave(0,4);
            Freeze=false;
            Note="已固定第一道巨浪的方向与缺口。关闭面板后移动开战，带琴律时可按 1 反制。";
        }

        public void Retry()
        {
            if(Drill>=0) PracticeLink(Drill);
            else if(compareWave) CompareBoss(hall.Returned,hall.HarmonyEquipped);
            else hall.StartPractice(hall.Mode);
        }

        public string Scenario => Drill>=0 ? "单靶" : Room.Duel==null ?
            (hall.Mode==0 ? "遗迹 "+hall.Map.seed : "浅水") :
            !Room.Current.powerReturned ? "首战" :
            System.Array.IndexOf(Room.Current.powers,Power.Harmony)>=0 ? "复战带琴律" : "复战无琴律";

        public void Pin()
        {
            Baseline=$"{Scenario}   {Hero.Form.Name}   {Seconds:0.0} 秒   伤害 {Dealt}   承伤 {Taken}   连段 {Links}   反制 {Counters}   DPS {Dps:0.0}";
            Note="已保留本次快照，重开后仍可比较。退出训练庭后清除。";
        }
    }
}
#endif
