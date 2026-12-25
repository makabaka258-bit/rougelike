using System;
using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    // All timing follows CombatRoom.Advance. No coroutines survive a pause or a room reset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class PoseidonDuel
    {
        public enum Move { Wall, Rush, Combo, Quake, Vortex, Columns, Beast, Atlantis, Strings, Symphony,
                           Spin, Blades, Surf, Undertow, Coral, Dive, Bubbles }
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
        readonly List<CombatEnemy> summons = new();
        readonly Queue<Action> history = new();
        readonly List<Beat> beats = new();
        readonly Transform marks;
        float clock, next, delta, rootUntil, readyAt, expires;
        bool opening = true, concert, ended;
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
            if (history.Count == GameData.Boss.memory) history.Dequeue();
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
            readyAt=clock+GameData.Boss.reply;
            if(room.Sound.Manager.Has(Audio.SoundId.Reply)) room.Sound.Manager.Play(Audio.SoundId.Reply);
            else room.Sound.Play(Cue.Note);
            room.Ring(Hero,1.2f,Purple);
            room.Report(CombatEventKind.Counter,power:Power.Harmony);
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
            closeTime=(Hero-Center).sqrMagnitude<=GameData.Spin.max*GameData.Spin.max ? closeTime+dt : 0;
            if (clock>=next && !Boss.Staggered)
            {
                var chosen=Draw();
                if(chosen.HasValue) StartMove(chosen.Value);
                else next=clock+GameData.Boss.retry;
            }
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

#if UNITY_EDITOR || DEBUG
        internal static string MoveLabel(Move move) => rules[(int)move].name;
        internal void ResetReply() => readyAt=clock;
        internal void SeedConcert()
        {
            // A fresh trial has no history. Only queue phantom patterns, never cast their originals.
            var at=Center;
            var target=Hero;
            Remember(()=>{ Phantom(at); Pillar(target,GameData.Columns.large,GameData.Columns.warning,GameData.Columns.heavy,true); });
            Remember(()=>{ Phantom(at); Ripple(at,.85f,GameData.Quake.speed1,true); });
            Remember(()=>{ Phantom(at); Swing(at,(target-at).normalized,180,4,.65f,false,true); });
        }
        // Isolate one pattern for Play Mode checks without changing the shipping input map.
        public void Preview(Move move)
        {
            if(!Boss.HasEcho && (move==Move.Symphony || move==Move.Strings)) return;
            beats.Clear();
            ResetDive();
            QuakeCharge=0;
            Boss.RaiseTrident(0);
            opening=false;
            StartMove(move);
        }
#endif
        void Detail(Cue cue)
        {
            if(!room.Sound.Manager.Has(Audio.SoundId.SeaWall+(int)CurrentMove))
                room.Sound.PlaySynthetic(cue);
        }

        void StartMove(Move move)
        {
            concert=false;
            RecordCast(move);
            room.Sound.PoseidonAction(move);
            Face(Hero-Center);
            float duration;
            switch(move)
            {
                case Move.Wall:
                    Hint=Boss.HasEcho?"穿过缺口，再等金色回响":"穿过缺口，或借石柱挡浪";
                    duration=CastWall(); break;
                case Move.Combo:
                    Hint="绕到背后，留一次闪避躲重砸";
                    Combo(); duration=GameData.Combo.duration; break;
                case Move.Rush:
                    Hint="方向锁定后侧闪，诱使他撞墙";
                    Rush(); duration=GameData.Rush.duration; break;
                case Move.Quake:
                    Hint="三圈变速震波，石柱后安全";
                    Quake(); duration=GameData.Quake.duration; break;
                case Move.Vortex:
                    Hint="闪出涡心，小心接下来的突刺";
                    Whirlpool(); After(GameData.Vortex.followUp,Rush); duration=GameData.Vortex.duration; break;
                case Move.Columns:
                    Hint="持续移动，最后一道水柱范围更大";
                    Columns(); duration=GameData.Columns.duration; break;
                case Move.Beast:
                    Hint="击破触手削韧，闪避可挣脱束缚";
                    Summon(); duration=GameData.Beast.duration; break;
                case Move.Atlantis:
                    Hint="登上青色石台，再避开落点";
                    Atlantis(); restFrom=clock+GameData.Atlantis.rest; duration=GameData.Atlantis.duration; break;
                case Move.Strings:
                    Hint="金弦依次震响，侧移离开亮线";
                    Strings(); duration=GameData.Strings.duration; break;
                case Move.Spin:
                    Hint="远离回旋范围，或迎着水刃闪避";
                    Spin(); duration=GameData.Spin.duration; break;
                case Move.Blades:
                    Hint="三道飞刃，找空隙或躲到柱后";
                    Blades(); duration=GameData.Blades.duration; break;
                case Move.Surf:
                    Hint="踏浪绕侧，留意横扫和水迹";
                    Surf(); duration=GameData.Surf.duration; break;
                case Move.Undertow:
                    Hint="横移离开逆流，被拉近后闪避横扫";
                    Undertow(); duration=GameData.Undertow.duration; break;
                case Move.Coral:
                    Hint="绕开珊瑚，击碎或用它挡浪";
                    Coral(); duration=GameData.Coral.duration; break;
                case Move.Dive:
                    Hint="追踪水纹，落点锁定后闪出圆圈";
                    Dive(); duration=GameData.Dive.duration; break;
                case Move.Bubbles:
                    Hint="击破泡沫，避免接触减速";
                    Bubbles(); duration=GameData.Bubbles.duration; break;
                case Move.Symphony:
                    Hint="幻影重奏旧招，破韧打断";
                    concert=true;
                    int n=0;
                    foreach(var play in history) After(GameData.Symphony.start+GameData.Symphony.gap*n++,play,true);
                    restFrom=clock+GameData.Symphony.rest; duration=GameData.Symphony.duration; break;
                default: throw new ArgumentOutOfRangeException(nameof(move));
            }
            next=clock+duration;
        }

        internal void Break()
        {
            if(!concert || Recovering) return;
            concert=false;
            // A poise break can arrive during a scheduled action. Invalidate in place.
            for(int i=0;i<beats.Count;i++)
                if(beats[i].phantom) beats[i]=new Beat { run=_=>{} };
            Caption="交响中断";
            Hint="破韧成功，趁机反击";
            restFrom=clock;
            next=clock+GameData.Boss.breakRest;
        }

        internal void Sever() { if(Boss.Life>0) Boss.Strain(GameData.Boss.sever); }

        internal void Clear()
        {
            if(ended) return;
            ended=true;
            ResetDive();
            slowUntil=0;
            QuakeCharge=0;
            Boss.RaiseTrident(0);
            rootUntil=0;
            response=null;
            beats.Clear();
            marks.gameObject.SetActive(false);
            foreach(var obj in summons) room.RemoveSummon(obj);
            summons.Clear();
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
        void Hurt(Vector3 from,int damage,bool blockable=true)
        {
            var v=Hero-from;
            if(!CoralCover(from,Hero) && !room.Blocked(from,v)) room.Player.Hit(damage,v.normalized,blockable);
        }
        void Friendly(Func<Vector3,bool> inArea,int damage,Vector3 origin,HashSet<CombatEnemy> struck=null)
        {
            foreach(var e in room.Enemies)
            {
                var v=Flat(e.transform.position)-origin;
                if(e.Life<=0 || !inArea(origin+v) || room.Blocked(origin,v) || (struck!=null && !struck.Add(e))) continue;
                e.Damage(room.Player.ScaleDamage(damage),v.normalized*1.4f,false,false,Contact.Music,source:DamageSource.Counter);
            }
        }
    }
}
