using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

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
            public readonly int percent;
            public readonly float cooldown,min,max;
            public readonly bool arena;
            public Rule(Move move,string name,Tier tier,int percent,float cooldown,
                        float min=0,float max=float.MaxValue,bool arena=false)
            {
                this.move=move; this.name=name; this.tier=tier; this.percent=percent;
                this.cooldown=cooldown; this.min=min; this.max=max; this.arena=arena;
            }
        }
        // Indexed by Move. Cooldowns start at cast time, independent of the recovery window.
        static readonly Rule[] rules = {
            new(Move.Wall,"滔天巨浪",Tier.Strong,100,15,arena:true),
            new(Move.Rush,"破浪突刺",Tier.Normal,100,4,3),
            new(Move.Combo,"怒涛三连击",Tier.Normal,100,4,max:8),
            new(Move.Quake,"海神震怒",Tier.Strong,90,12,arena:true),
            new(Move.Vortex,"深渊漩涡",Tier.Strong,80,16),
            new(Move.Columns,"深海审判",Tier.Strong,75,14),
            new(Move.Beast,"海兽召唤",Tier.Strong,65,22),
            new(Move.Atlantis,"亚特兰蒂斯之怒",Tier.Strong,50,35,arena:true),
            new(Move.Strings,"神弦囚笼",Tier.Harmony,70,20,arena:true),
            new(Move.Symphony,"诸神交响曲",Tier.Harmony,40,30,arena:true),
            new(Move.Spin,"潮汐回旋",Tier.Normal,100,2,max:3.5f),
            new(Move.Blades,"裂海飞刃",Tier.Normal,100,3,5),
            new(Move.Surf,"海神踏浪",Tier.Normal,100,4,3,10),
            new(Move.Undertow,"海渊倒流",Tier.Normal,100,5,2,7),
            new(Move.Coral,"珊瑚破土",Tier.Normal,100,6),
            new(Move.Dive,"深海潜行",Tier.Normal,100,6),
            new(Move.Bubbles,"泡沫监牢",Tier.Normal,100,6)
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
            hp>80 ? (80,20,0) : hp>60 ? (65,25,10) : hp>40 ? (50,30,20) :
            hp>20 ? (40,35,25) : (30,40,30);

        bool Eligible(Rule rule,float hp,float distance)
        {
            if(hp>rule.percent || Remaining(rule.move)>0 || distance<rule.min || distance>rule.max) return false;
            if(rule.tier==Tier.Harmony && !Boss.HasEcho) return false;
            if(rule.move==Move.Symphony && history.Count<3) return false;
            if(rule.move==Move.Spin && closeTime<.65f) return false;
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
            ready[(int)move]=clock+rules[(int)move].cooldown;
            if(move==Move.Atlantis) firstAtlantis=false;
            if(move==Move.Symphony) firstSymphony=false;
            restFrom=float.PositiveInfinity;
        }

        public bool RepetitionBlocks(Move move)=>repeats>=2 && CurrentMove==move;
#if UNITY_EDITOR
        public bool CanChoose(Move move,float distance) =>
            Eligible(rules[(int)move],Boss.Life*100f/Boss.MaxLife,distance);
        public static (int normal,int strong,int harmony) CheckWeights(float hp)=>Weights(hp);
#endif
    }
}
