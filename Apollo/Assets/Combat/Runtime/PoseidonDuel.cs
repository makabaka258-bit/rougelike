using System;
using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;
using Random = UnityEngine.Random;

namespace Apollo.Combat
{
    // All timing follows CombatRoom.Advance. No coroutines survive a pause or a room reset.
    public sealed partial class PoseidonDuel
    {
        public enum Move { Wall, Rush, Combo, Quake, Vortex, Columns, Beast, Atlantis, Strings, Symphony }
        static readonly string[] names = { "滔天巨浪", "破浪突刺", "怒涛三连击", "海神震怒", "深渊漩涡",
            "深海审判", "海兽召唤", "亚特兰蒂斯之怒", "神弦囚笼", "诸神交响曲" };
        public CombatEnemy Boss { get; }
        public string Caption { get; private set; } = "潮汐之主";
        public string Hint { get; private set; } = "穿过浪隙，或躲到石柱后";
        public bool Rooted => clock < rootUntil;
        public float Cooldown => Mathf.Max(0, readyAt-clock);
        public string Answer => clock < expires && response != null ? answer : "";
        readonly CombatRoom room;
        readonly CharacterController motor, heroMotor;
        readonly Rect bounds;
        Vector3 Hero => Flat(room.Player.transform.position);
        Vector3 Center => Flat(Boss.transform.position);
        readonly List<CombatEnemy> arms = new();
        readonly List<Move> deck = new();
        readonly Queue<Action> history = new();
        readonly List<Beat> beats = new();
        readonly Transform marks;
        float clock, next, delta, rootUntil, readyAt, expires;
        bool opening = true, firstDeck = true, concert, ended;
        string answer;
        Action response;
        struct Beat
        {
            public float start, duration;
            public Action<float> run;
            public bool phantom;
        }

        internal PoseidonDuel(CombatRoom owner, CombatEnemy boss, Transform parent)
        {
            room = owner;
            Boss = boss;
            motor = boss.GetComponent<CharacterController>();
            heroMotor = room.Player.GetComponent<CharacterController>();
            bounds = room.Current.bounds;
            marks = Group(parent,"Tide patterns",Vector3.zero);
        }

        void During(float delay,float duration,Action<float> run,bool phantom=false)
        {
            beats.Add(new Beat {start=clock+delay,duration=duration,run=run,phantom=phantom});
        }
        void After(float delay,Action run,bool phantom=false) => During(delay,0,_=>run(),phantom);
        void Remember(Action replay)
        {
            if (!Boss.HasEcho) return;
            if (history.Count == 3) history.Dequeue();
            history.Enqueue(replay);
        }
        void Offer(string name, float duration, Action action)
        {
            if (Boss.HasEcho) return;
            answer=name;
            expires=clock+duration;
            response=action;
        }
        internal bool Reply()
        {
            if (ended || Boss.HasEcho || Answer=="" || Cooldown>0) return false;
            var act=response;
            response=null;
            readyAt=clock+3;
            room.Sound.Play(Cue.Note);
            room.Ring(Hero,1.2f,Purple);
            act();
            return true;
        }

        internal void Tick(float dt)
        {
            if (ended || Boss.Life<=0 || room.Player.Life<=0 || dt<=0) return;
            delta=dt;
            clock+=dt;
            used=0;
            if(room.Player.Dashing) rootUntil=0;
            if (clock>=next && !Boss.Staggered) StartMove(Draw());
            // Run in insertion order so the final tracking sample precedes the locked strike.
            for (int i=0;i<beats.Count;)
            {
                var b=beats[i];
                if (b.start>clock) { i++; continue; }
                float p=b.duration<=0 ? 1 : Mathf.Clamp01((clock-b.start)/b.duration);
                if (p>=1) beats.RemoveAt(i); else i++;
                b.run(p);
                if (Boss.Life<=0 || room.Player.Life<=0) break;
            }
            for(int i=used;i<visible;i++) pool[i].gameObject.SetActive(false);
            visible=used;
        }

        Move Draw()
        {
            if (opening) { opening=false; return Move.Wall; }
            if (deck.Count==0)
            {
                deck.AddRange(new[]{Move.Combo,Move.Rush,Move.Quake,Move.Columns,Move.Beast,Move.Atlantis,Move.Vortex});
                if(!firstDeck) deck.Add(Move.Wall);
                firstDeck=false;
                if(Boss.HasEcho) { deck.Add(Move.Strings); deck.Add(Move.Symphony); }
                for(int i=deck.Count-1;i>0;i--)
                {
                    int j=Random.Range(0,i+1);
                    (deck[i],deck[j])=(deck[j],deck[i]);
                }
            }
            int pick=deck.Count-1;
            if(deck[pick]==Move.Symphony && history.Count<3) pick=0;
            var move=deck[pick];
            deck.RemoveAt(pick);
            return move;
        }

#if UNITY_EDITOR
        // Isolate one pattern for Play Mode checks without changing the shipping input map.
        public void Preview(Move move)
        {
            if(!Boss.HasEcho && (move==Move.Symphony || move==Move.Strings)) return;
            beats.Clear();
            opening=false;
            StartMove(move);
        }
#endif
        void StartMove(Move move)
        {
            concert=false;
            Caption=names[(int)move];
            room.Sound.Play(Cue.Warn);
            Face(Hero-Center);
            float duration;
            switch(move)
            {
                case Move.Wall:
                    Hint=Boss.HasEcho?"穿过缺口，再等金色回响":"穿过缺口，或借石柱挡浪";
                    CastWall(); duration=Boss.HasEcho?3.6f:2.9f; break;
                case Move.Combo:
                    Hint="绕到背后，留一次闪避躲重砸";
                    Combo(); duration=3.85f; break;
                case Move.Rush:
                    Hint="方向锁定后侧闪，诱使他撞墙";
                    Rush(); duration=2.6f; break;
                case Move.Quake:
                    Hint="三圈变速震波，石柱后安全";
                    Quake(); duration=4.05f; break;
                case Move.Vortex:
                    Hint="闪出涡心，小心接下来的突刺";
                    Whirlpool(); After(2.25f,Rush); duration=6.25f; break;
                case Move.Columns:
                    Hint="持续移动，第五道水柱范围翻倍";
                    Columns(); duration=3.25f; break;
                case Move.Beast:
                    Hint="击破触手削韧，闪避可挣脱束缚";
                    Summon(); duration=4.1f; break;
                case Move.Atlantis:
                    Hint="登上青色石台，再避开落点";
                    Atlantis(); duration=6.1f; break;
                case Move.Strings:
                    Hint="金弦依次震响，侧移离开亮线";
                    Strings(); duration=3.4f; break;
                default:
                    Hint="幻影重奏前三招，破韧打断";
                    concert=true;
                    int n=0;
                    foreach(var play in history) After(.75f+1.08f*n++,play,true);
                    duration=7.45f; break;
            }
            next=clock+duration;
        }

        internal void Break()
        {
            if(!concert) return;
            concert=false;
            // A reflected hit can break poise during the scheduler loop. Invalidate in place.
            for(int i=0;i<beats.Count;i++)
                if(beats[i].phantom) beats[i]=new Beat { run=_=>{} };
            Caption="交响中断";
            Hint="破韧成功，趁机反击";
            next=clock+1.35f;
        }

        internal void Sever() { if(Boss.Life>0) Boss.Strain(60); }

        internal void Clear()
        {
            if(ended) return;
            ended=true;
            rootUntil=0;
            response=null;
            beats.Clear();
            marks.gameObject.SetActive(false);
            foreach(var arm in arms) room.RemoveSummon(arm);
            arms.Clear();
        }

        public float Leap { get; private set; }

        void Face(Vector3 dir)
        {
            if(dir.sqrMagnitude>.001f) Boss.transform.rotation=Quaternion.LookRotation(dir);
        }
        Vector3 Inside(Vector3 p,float margin)
        {
            return new Vector3(Mathf.Clamp(p.x,bounds.xMin+margin,bounds.xMax-margin),0,
                               Mathf.Clamp(p.z,bounds.yMin+margin,bounds.yMax-margin));
        }
        void Hurt(Vector3 from,int damage)
        {
            var v=Hero-from;
            if(!room.Blocked(from,v)) room.Player.Hit(damage,v.normalized);
        }
        void Friendly(Func<Vector3,bool> inArea,int damage,Vector3 origin,HashSet<CombatEnemy> struck=null)
        {
            foreach(var e in room.Enemies)
            {
                var v=Flat(e.transform.position)-origin;
                if(e.Life<=0 || !inArea(origin+v) || room.Blocked(origin,v) || (struck!=null && !struck.Add(e))) continue;
                e.Damage(room.Player.ScaleDamage(damage),v.normalized*1.4f,false,false,Contact.Music);
            }
        }
    }
}
