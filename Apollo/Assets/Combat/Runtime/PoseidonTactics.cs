using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class PoseidonDuel
    {
        enum Tier { Normal, Strong, Harmony }
        readonly struct Rule
        {
            public readonly Move move;
            public readonly string name;
            public readonly Tier tier;
            readonly System.Func<BalanceData,MoveSpec> read;
            public MoveSpec Spec => read(GameData);
            public readonly bool arena;
            public Rule(Move move,string name,Tier tier,System.Func<BalanceData,MoveSpec> read,bool arena=false)
            {
                this.move=move; this.name=name; this.tier=tier; this.read=read; this.arena=arena;
            }
        }
        // Indexed by Move. Cooldowns start at cast time, independent of the recovery window.
        static readonly Rule[] rules = {
            new(Move.Wall,"滔天巨浪",Tier.Strong,d=>d.Wall,true),
            new(Move.Rush,"破浪突刺",Tier.Normal,d=>d.Rush),
            new(Move.Combo,"怒涛三连击",Tier.Normal,d=>d.Combo),
            new(Move.Quake,"海神震怒",Tier.Strong,d=>d.Quake,true),
            new(Move.Vortex,"深渊漩涡",Tier.Strong,d=>d.Vortex),
            new(Move.Columns,"深海审判",Tier.Strong,d=>d.Columns),
            new(Move.Beast,"海兽召唤",Tier.Strong,d=>d.Beast),
            new(Move.Atlantis,"亚特兰蒂斯之怒",Tier.Strong,d=>d.Atlantis,true),
            new(Move.Strings,"神弦囚笼",Tier.Harmony,d=>d.Strings,true),
            new(Move.Symphony,"诸神交响曲",Tier.Harmony,d=>d.Symphony,true),
            new(Move.Spin,"潮汐回旋",Tier.Normal,d=>d.Spin),
            new(Move.Blades,"裂海飞刃",Tier.Normal,d=>d.Blades),
            new(Move.Surf,"海神踏浪",Tier.Normal,d=>d.Surf),
            new(Move.Undertow,"海渊倒流",Tier.Normal,d=>d.Undertow),
            new(Move.Coral,"珊瑚破土",Tier.Normal,d=>d.Coral),
            new(Move.Dive,"深海潜行",Tier.Normal,d=>d.Dive),
            new(Move.Bubbles,"泡沫监牢",Tier.Normal,d=>d.Bubbles)
        };
        readonly float[] ready=new float[rules.Length];
        readonly List<Move>[] choices={new(),new(),new()};
        int repeats;
        float closeTime,restFrom=float.PositiveInfinity;
        bool firstAtlantis=true,firstSymphony=true;
        public Move CurrentMove { get; private set; }
        public bool Recovering=>clock>=restFrom && clock<next;
        public float Remaining(Move move)=>Mathf.Max(0,ready[(int)move]-clock);

        static (int normal,int strong,int harmony) Weights(float hp) =>
            hp>GameData.Phase1.above ? (GameData.Phase1.normal,GameData.Phase1.strong,GameData.Phase1.harmony) :
            hp>GameData.Phase2.above ? (GameData.Phase2.normal,GameData.Phase2.strong,GameData.Phase2.harmony) :
            hp>GameData.Phase3.above ? (GameData.Phase3.normal,GameData.Phase3.strong,GameData.Phase3.harmony) :
            hp>GameData.Phase4.above ? (GameData.Phase4.normal,GameData.Phase4.strong,GameData.Phase4.harmony) :
            (GameData.Phase5.normal,GameData.Phase5.strong,GameData.Phase5.harmony);

        bool Eligible(Rule rule,float hp,float distance)
        {
            if(hp>rule.Spec.threshold || Remaining(rule.move)>0 || distance<rule.Spec.min || distance>rule.Spec.max) return false;
            if(rule.tier==Tier.Harmony && !Boss.HasEcho) return false;
            if(rule.move==Move.Symphony && history.Count<GameData.Boss.memory) return false;
            if(rule.move==Move.Spin && closeTime<GameData.Spin.closeTime) return false;
            if(rule.arena && repeats>0 && rules[(int)CurrentMove].arena) return false;
            return !RepetitionBlocks(rule.move);
        }

        Move? Draw()
        {
            if(opening) return Move.Wall;
            float hp=Boss.Life*100f/Boss.MaxLife;
            float distance=(Hero-Center).magnitude;
            foreach(var list in choices) list.Clear();
            foreach(var rule in rules)
            {
                if(!Eligible(rule,hp,distance)) continue;
                if(rule.move==Move.Atlantis && firstAtlantis) return rule.move;
                if(rule.move==Move.Symphony && firstSymphony) return rule.move;
                choices[(int)rule.tier].Add(rule.move);
            }
            // Roll the category first so adding more normals never dilutes a strong roll.
            // Unavailable categories (including returned Harmony) redistribute proportionally.
            var (normal,strong,harmony)=Weights(hp);
            if(choices[0].Count==0) normal=0;
            if(choices[1].Count==0) strong=0;
            if(choices[2].Count==0) harmony=0;
            int total=normal+strong+harmony;
            if(total==0) return null;
            int roll=Random.Range(0,total);
            var pool=choices[roll<normal?0:roll<normal+strong?1:2];
            return pool[Random.Range(0,pool.Count)];
        }

        void RecordCast(Move move)
        {
            opening=false;
            repeats=CurrentMove==move ? repeats+1 : 1;
            CurrentMove=move;
            Caption=rules[(int)move].name;
            ready[(int)move]=clock+rules[(int)move].Spec.cooldown;
            if(move==Move.Atlantis) firstAtlantis=false;
            if(move==Move.Symphony) firstSymphony=false;
            restFrom=float.PositiveInfinity;
        }

        public bool RepetitionBlocks(Move move)=>repeats>=GameData.Boss.maxRepeat && CurrentMove==move;
#if UNITY_EDITOR
        public bool CanChoose(Move move,float distance) =>
            Eligible(rules[(int)move],Boss.Life*100f/Boss.MaxLife,distance);
        public static (int normal,int strong,int harmony) CheckWeights(float hp)=>Weights(hp);
#endif
    }
}
