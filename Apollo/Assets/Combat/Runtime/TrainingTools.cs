#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using Apollo.Audio;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    // Created only by TrainingHall. A standalone CombatRoom never opts in.
    public sealed partial class TrainingTools
    {
        readonly TrainingHall hall;
        CombatRoom Room => hall.Room;
        ApolloPlayer Hero => Room.Player;
        AudioSource preview;
        public bool Open { get; private set; }
        public bool Hold { get; private set; }
        public bool Immortal, Endless, NoCooldown, Freeze, Stats, Colliders;
        public float Speed=1, DamageScale=1;
        public float Seconds, Fps;
        public int Dealt, Taken;
        public float Dps => Seconds>0 ? Dealt/Seconds : 0;
        public string Note { get; internal set; }="";
        public string Seed { get; internal set; }
        public int Alive
        {
            get
            {
                int count=0;
                foreach(var e in Room.Enemies) if(e.Life>0) count++;
                return count;
            }
        }
        public TrainingTools(TrainingHall owner)
        {
            hall=owner;
            Room.Observed+=Observe;
        }

        public bool ReloadBalance(Func<string,string> source=null)
        {
            if(!Open) Toggle();
            bool ok=Balance.TryReload(out var message,source);
            if(ok)
            {
                Room.Tuning=new CombatTuning();
                hall.RebuildAfterReload();
            }
            Note=message;
            if(!ok) Debug.LogWarning(message);
            return ok;
        }

        internal bool HandleKeys()
        {
            Fps=Mathf.Lerp(Fps,1/Mathf.Max(.001f,Time.unscaledDeltaTime),.12f);
            if(Input.GetKeyDown(KeyCode.F8)) { ReloadBalance(); return true; }
            if(Input.GetKeyDown(KeyCode.F5) || (Open && Input.GetKeyDown(KeyCode.Escape)))
            {
                Toggle();
                return true;
            }
            if(hall.TuningOpen) return false;
            if(!hall.Survey && Input.GetKeyDown(KeyCode.F6)) SetHold(!Hold);
            if(!hall.Survey && Input.GetKeyDown(KeyCode.F7)) Step();
            return Open;
        }

        public void Toggle()
        {
            if(!Open && hall.TuningOpen) hall.ToggleTuning();
            Open=!Open;
            if(!Open)
            {
                StopPreview();
                Room.WaitForRelease=true;
            }
            Note="";
            Seed=hall.Map.seed.ToString();
            hall.RefreshPause();
            Room.Sound.Manager.Play(Open?SoundId.UiOpen:SoundId.UiBack);
        }

        internal void OnRestart()
        {
            StopPreview();
            Seed=hall.Map.seed.ToString();
            hall.RefreshPause();
            Note="已重开试炼，战斗统计归零";
        }

        public void SetHold(bool hold)
        {
            Hold=hold;
            hall.RefreshPause();
        }

        public void Step()
        {
            if(Room.Finished || hall.Survey || hall.TuningOpen) { Note="请先返回战斗或重开试炼"; return; }
            Hold=true;
            Room.Waiting=false;
            Room.Paused=false;
            try { Room.Simulate(1f/60,new CombatInput{aim=Hero.Aim}); }
            finally { hall.RefreshPause(); }
            Note="已推进 1/60 秒，F6 恢复连续运行";
        }

        public void ResetOptions()
        {
            Immortal=Endless=NoCooldown=Freeze=Stats=Colliders=false;
            Speed=DamageScale=1;
            SetHold(false);
            StopPreview();
            Note="已关闭调试开关，保留本场进度和 F4 参数";
        }

        public void RefreshSkills()
        {
            Room.ResetTimers();
            Hero.ResetTimers();
            Room.Duel?.ResetReply();
        }

        public void SetHealth(int hp)
        {
            if(Room.Finished) { Note="战斗已结束，请重开"; return; }
            Hero.SetTestHealth(hp);
        }

        public void Equip(int index)
        {
            if(Room.Finished || index<0 || index>=ArsenalForm.Names.Length) return;
            hall.TestEquip(index);
        }

        public bool MapSeed(string value)
        {
            if(!int.TryParse(value,out int number) || number<1000 || number>9999)
            {
                Note="地图种子应为 1000 至 9999 的整数";
                return false;
            }
            hall.LoadSeed(number);
            return true;
        }

        bool Vacant(Vector3 p)
        {
            if(!Room.Current.bounds.Contains(new Vector2(p.x,p.z))) return false;
            if(Room.Navigation!=null && !Room.Navigation.CanStand(p)) return false;
            if(Physics.CheckCapsule(p+Vector3.up*.48f,p+Vector3.up*1.2f,.46f,CombatRoom.Walls,
                QueryTriggerInteraction.Ignore)) return false;
            foreach(var e in Room.Enemies)
                if(e.Life>0 && Flat(e.transform.position-p).sqrMagnitude<1.6f) return false;
            return true;
        }

        public bool Teleport(Vector3 at)
        {
            at=Flat(at);
            if(hall.Mode!=0 || Room.Finished || !Vacant(at)) { Note="请选择遗迹内空闲的可走地块"; return false; }
            Hero.Warp(at);
            hall.Map.RouteTo(at);
            Note=$"已传送到  ({at.x:0}, {at.z:0})";
            return true;
        }

        public bool AddEnemy(EnemyKind kind)
        {
            if(Room.Finished || Room.Duel!=null || kind is not (EnemyKind.Pursuer or EnemyKind.Oracle))
            {
                Note="请在未结束的遗迹或浅水试验中刷怪";
                return false;
            }
            if(Alive>=GameData.Trial.cap) { Note=$"场上最多同时保留 {GameData.Trial.cap} 名普通敌人"; return false; }
            var origin=Flat(Hero.transform.position);
            for(int r=3;r<=6;r++)
            for(int j=0;j<16;j++)
            {
                var point=origin+Turn(Hero.Aim,22.5f*j)*r;
                if(!Vacant(point) || Room.Blocked(origin,point-origin)) continue;
                Room.Spawn(kind,point);
                Note=kind==EnemyKind.Pursuer?"已加入近战追击者":"已加入远程敌人";
                return true;
            }
            Note="附近没有足够的空位，请换个位置";
            return false;
        }

        public void ClearEnemies()
        {
            if(Room.Duel!=null || Room.Finished) return;
            Room.ClearPracticeEnemies();
            Note="已移除普通敌人和飞行物。可重新刷怪，继续模拟将触发清场";
        }

        public void BossHealth(int percent)
        {
            if(Room.Duel==null || Room.Finished) return;
            var boss=Room.Duel.Boss;
            boss.SetTestHealth(Mathf.RoundToInt(boss.MaxLife*Mathf.Clamp(percent,1,100)/100f));
            Note="生命已调整，当前招式结束后按正常规则选招";
        }

        public bool PreviewMove(PoseidonDuel.Move move)
        {
            if(hall.Returned && move is PoseidonDuel.Move.Symphony or PoseidonDuel.Move.Strings)
            {
                Note="复战已失去琴律，切换首战后可用";
                return false;
            }
            int hp=Room.Duel?.Boss.Life ?? 0;
            hall.StartPractice(1);
            if(hp>0) Room.Duel.Boss.SetTestHealth(hp);
            Freeze=false;
            if(move==PoseidonDuel.Move.Symphony) Room.Duel.SeedConcert();
            Room.Duel.Preview(move);
            Room.Waiting=false;
            Note="已重开首领试炼并指定起手，关闭面板即可观察";
            return true;
        }

        public void TogglePower(Power power)
        {
            if(hall.Mode!=2 || Room.Finished) return;
            var list=new List<Power>(Room.Current.powers);
            if(!list.Remove(power)) list.Add(power);
            Room.SetPowers(list.ToArray());
            Note="神力按加入顺序分配至数字键，仅本场生效";
        }

        public void StopPreview()
        {
            if(!preview) return;
            preview.Stop();
            preview.clip=null;
        }

        public bool Listen(SoundId id)
        {
            StopPreview();
            var audio=Room.Sound.Manager;
            var entry=audio.Bank ? audio.Bank.Get(id) : null;
            bool assigned=entry?.Assigned==true;
            AudioClip clip=assigned ? entry.Choose(new System.Random(),null) :
                (int)id>=0 && (int)id<=(int)Cue.Warn ? Room.Sound.Sample((Cue)id) : null;
            if(!clip) { Note="这个事件尚未配置素材"; return false; }
            if(!preview) preview=hall.gameObject.AddComponent<AudioSource>();
            preview.playOnAwake=false;
            preview.clip=clip;
            preview.volume=audio.Level(AudioBus.Master)*audio.Level(AudioBank.Bus(id))*(assigned?entry.volume:.45f);
            preview.Play();
            Note="单独试听  "+clip.name+"   ·   "+clip.length.ToString("0.0")+" 秒";
            return true;
        }
    }

    public sealed partial class TrainingHall
    {
        internal void RebuildAfterReload()
        {
            Map.Dispose();
            Map=null;
            Room.Tools.Retry();
        }

        internal void LoadSeed(int number)
        {
            if(seed!=number)
            {
                Map.Dispose();
                Map=null;
                seed=number;
            }
            StartPractice(0);
        }
        internal void TestEquip(int index)
        {
            weapon=(Weapon)(index/2);
            Room.Player.TestForm(weapon,index%2!=0);
        }
        public void TestBoss(bool returned,bool equipped=true)
        {
            Returned=returned;
            HarmonyEquipped=equipped;
            StartPractice(1);
        }
    }

    public sealed partial class CombatRoom
    {
        internal void ResetTimers() => System.Array.Clear(cooldown,0,cooldown.Length);
        internal void ClearPracticeEnemies()
        {
            foreach(var shot in shots) Destroy(shot.art.gameObject);
            shots.Clear();
            for(int i=enemies.Count-1;i>=0;i--) RemoveSummon(enemies[i]);
            attackSpacing=0;
        }
    }

    public sealed partial class ApolloPlayer
    {
        internal float LinkWindow => Stage>0 ? chain : 0;
        internal void SetTestHealth(int hp) => Life=Mathf.Clamp(hp,1,GameData.Hero.maxHealth);
        internal void ResetTimers() { BuffCooldown=switchLock=0; }
        internal void RefillDash() { Charges=GameData.Hero.charges; dashCooldown=0; }
        void CancelMotion()
        {
            dashTime=stagger=0;
            movement=push=Vector3.zero;
            ResetAction();
            selector.Clear();
        }
        internal void TestForm(Weapon id,bool second)
        {
            CancelMotion();
            Equip(id);
            switchLock=0;
            Transformed=second;
            ShowForm();
        }
        internal void Warp(Vector3 at)
        {
            CancelMotion();
            motor.enabled=false;
            transform.position=at;
            motor.enabled=true;
            Physics.SyncTransforms();
        }
    }
}
#endif
