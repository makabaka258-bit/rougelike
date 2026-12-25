using System;
using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class CombatRoom : MonoBehaviour
    {
        // Default layer for B's static room colliders. Combat actors use Ignore Raycast.
        public const int Walls = 1 << 0;
        public Material stone;
        public ApolloPlayer playerPrefab;
        public Camera view;
        public ApolloPlayer Player { get; private set; }
        public bool Finished { get; private set; }
        public IReadOnlyList<CombatEnemy> Enemies => enemies;
        public event Action<CombatResult> Resolved;
        // Subscribers register new form pairs before the entry weapon is equipped.
        public event Action<ApolloPlayer> ConfigureWeapons;
        public event Action Interacted;
        public RoomRequest Current { get; private set; }
        public PoseidonDuel Duel { get; private set; }
        public TrainingMap Navigation { get; set; }
        bool paused;
        public bool Paused
        {
            get=>paused;
            set
            {
                paused=value;
                if(Sound && Sound.Manager) Sound.Manager.PauseWorld(value);
            }
        }
        public bool Waiting { get; set; }
        public bool WaitForRelease { get; set; }
#if UNITY_EDITOR || DEBUG
        public TrainingTools Tools { get; internal set; }
#endif
        readonly List<CombatEnemy> enemies = new();
        Transform actors;
        public ICombatInput InputSource { get; set; } = new MouseCombatInput();
        public event Action SwapRequested;
        public float HitStop => Player ? Player.StopRemaining : 0;
        readonly float[] cooldown = new float[3];

        public void Begin(RoomRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.runId) ||
                string.IsNullOrWhiteSpace(request.roomId) || string.IsNullOrWhiteSpace(request.settlementId) ||
                request.enemies == null || request.enemies.Length == 0 || request.bounds.width < 2 ||
                request.bounds.height < 2 || request.health < 1 ||
                !request.bounds.Contains(new Vector2(request.spawn.x, request.spawn.z)))
                throw new ArgumentException("Invalid room, spawn or encounter ID");
            CheckPowers(request.powers);
            if (Array.FindAll(request.enemies, e => e.kind == EnemyKind.TideKeeper).Length > 1 ||
                Array.Exists(request.enemies, e => e.kind is EnemyKind.Tentacle or EnemyKind.Coral or EnemyKind.Bubble))
                throw new ArgumentException("Only one Poseidon per room. Sea creatures and obstacles are summoned in combat.");
            if (actors)
            {
                actors.gameObject.SetActive(false);
                Destroy(actors.gameObject);
            }
            Current = request;
            Elapsed = 0;
#if UNITY_EDITOR || DEBUG
            Tools?.BeginReview();
#endif
            Finished = Paused = Waiting = false;
            enemies.Clear();
            shots.Clear();
            pendingAreas.Clear(); boltHits.Clear();
            focusTime=0;
            shakeTime=attackSpacing=0;
            if(!Sound) Sound=gameObject.AddComponent<CombatSound>();
            Sound.Setup(view,Tuning);
            Sound.Manager.ResetEncounter();
            Array.Clear(cooldown, 0, 3);
            actors = Group(transform, "Encounter", Vector3.zero);
            Player = Instantiate(playerPrefab, request.spawn, Quaternion.identity, actors);
            Player.Initialize(this, request.weapon, request.health, ConfigureWeapons);
            Duel = null;
            foreach (var info in request.enemies)
            {
                var enemy = Spawn(info.kind,info.at);
                if (enemy.Boss) Duel = new PoseidonDuel(this,enemy,actors);
            }
            PrepareWater(request.pools);
            Physics.SyncTransforms();
        }

        internal CombatEnemy Spawn(EnemyKind kind, Vector3 at)
        {
            var t = Group(actors,kind.ToString(),Vector3.zero);
            t.position = at;
            t.gameObject.layer = 2;
            var enemy = t.gameObject.AddComponent<CombatEnemy>();
            enemy.Initialize(this,kind,Current.powerReturned);
            enemies.Add(enemy);
            return enemy;
        }

        internal void RemoveSummon(CombatEnemy enemy)
        {
            enemies.Remove(enemy);
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }

        public void Constrain(Transform t, float radius)
        {
            var b = Current.bounds;
            var p = t.position;
            p.x = Mathf.Clamp(p.x, b.xMin + radius, b.xMax - radius);
            p.z = Mathf.Clamp(p.z, b.yMin + radius, b.yMax - radius);
            if (p != t.position) t.position = p;
        }

        void Update()
        {
            if (!Player || Finished || Paused) return;
            var frame=InputSource.Read(view,Player.transform.position);
            // Undo only the screen shake when projecting mouse aim onto the ground.
            if(InputSource is MouseCombatInput && Mathf.Abs(view.transform.forward.y)>.001f)
                frame.aim-=Flat(AppliedKick-view.transform.forward*(AppliedKick.y/view.transform.forward.y));
            float dt=Time.deltaTime;
#if UNITY_EDITOR || DEBUG
            if(Tools!=null)
            {
                if(Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.F7) || Input.GetKeyDown(KeyCode.F8)) return;
                dt*=Tools.Speed;
            }
#endif
            Simulate(dt,frame);
        }

        public void Simulate(float elapsed,CombatInput input)
        {
            if (!Player || Finished || Paused) return;
            if(WaitForRelease)
            {
                WaitForRelease=input.attack || input.attackDown;
                input.attack=input.attackDown=false;
            }
            if(Waiting)
            {
                if(input.swap) { SwapRequested?.Invoke(); input.swap=false; }
                if(!input.attack && !input.attackDown && !input.specialDown && !input.special && !input.dodge &&
                   input.move.sqrMagnitude<.01f && input.power==0 && !input.morph && !input.interact) return;
                Waiting=false;
            }
            Player.TickBuff(elapsed);
#if UNITY_EDITOR || DEBUG
            if(Tools?.NoCooldown==true) Tools.RefreshSkills();
#endif
            shakeTime=Mathf.Max(0,shakeTime-elapsed);
            float dt=Mathf.Min(elapsed,.05f);
            if(input.swap && Player.Phase==AttackPhase.Ready) SwapRequested?.Invoke();
            Player.Tick(dt,input);
            for(int i=0;i<Current.powers.Length;i++)
            {
                cooldown[i]-=dt;
                if(input.power==i+1) Cast(i,Player.transform.position+input.aim);
            }
            Advance(dt);
            if(!Finished && input.interact) Interacted?.Invoke();
        }

        public void Advance(float dt)
        {
            if (Finished) return;
#if UNITY_EDITOR || DEBUG
            if(Tools!=null) Tools.Seconds+=dt;
#endif
            Elapsed+=dt;
            attackSpacing-=dt;
            Navigation?.RouteTo(Player.transform.position);
            TickWater(dt);
#if UNITY_EDITOR || DEBUG
            if(Tools?.Freeze!=true && !(Tools?.Drill>=0))
#endif
            {
                Duel?.Tick(dt);
                foreach (var e in enemies) e.Tick(dt);
            }
            TickAreas(dt);
            TickShots(dt);
            ResolveIfDone();
        }

        public void ResolveIfDone()
        {
            if (Finished || !Player) return;
            if (Duel != null && (Duel.Boss.Life == 0 || Player.Life == 0)) Duel.Clear();
            if (Player.Life > 0 && enemies.Exists(e => e.Life > 0)) return;
            Finished = true;
            Player.FinishArsenal();
            pendingAreas.Clear();
            Sound.Manager.Play(Player.Life>0 ? Audio.SoundId.Victory : Audio.SoundId.Defeat);
            var voice=Player.Life==0 ? Audio.SoundId.VoiceDeath :
                Duel!=null && Sound.Manager.Has(Audio.SoundId.VoiceBossDeath) ?
                Audio.SoundId.VoiceBossDeath : Audio.SoundId.VoiceVictory;
            Sound.Manager.Play(voice);
            Resolved?.Invoke(new CombatResult(Current, Player.Life));
        }

        public bool Blocked(Vector3 origin, Vector3 delta) =>
            Physics.Raycast(origin + Vector3.up * .8f, delta.normalized, delta.magnitude, Walls, QueryTriggerInteraction.Ignore);

        public void Pulse(float reach, int damage)
        {
            var p = Player.transform.position;
            Ring(p, reach, Purple);
            foreach (var e in enemies)
            {
                var v = Flat(e.transform.position - p);
                if (v.magnitude <= reach && !Blocked(p, v)) e.Damage(damage, v.normalized * GameData.Lyre.push,false,false,Contact.Finisher,Player.LastAttack);
            }
        }

        sealed class Shot
        {
            public Transform art;
            public Vector3 velocity;
            public float time, width;
            public bool hostile, homing, bolt, wave;
            public AttackStamp attack;
            public float trail;
            public CombatEnemy target;
            public HashSet<CombatEnemy> pierced;
            public int damage;
        }
        readonly List<Shot> shots = new();

        public void Shoot(Vector3 from, Vector3 aim, float power, bool hostile)
        {
            AddShot(from, aim, hostile, hostile ? Rose : Gold, GameData.Oracle.width, hostile ? GameData.Oracle.speed : GameData.Projectiles.speed + power * GameData.Projectiles.speedBonus,
                    hostile ? GameData.Oracle.hit : GameData.Projectiles.shot + Mathf.RoundToInt(power * GameData.Projectiles.power));
        }
        public void Wave(Vector3 from, Vector3 aim, bool echo)
        {
            AddShot(from, aim, true, echo ? Purple : Ice, GameData.Projectiles.waveWidth, GameData.Projectiles.waveSpeed, GameData.Projectiles.waveDamage).wave=true;
        }
        public void Arrow(Vector3 origin,Vector3 direction,int damage,bool giant)
        {
            var shot=AddShot(origin,direction,false,giant?Ice:Gold,giant?GameData.SunBow.giantWidth:GameData.SunBow.width,giant?GameData.SunBow.giantSpeed:GameData.SunBow.speed,damage);
            shot.attack=Player.LastAttack;
            if(!giant) return;
            shot.pierced=new HashSet<CombatEnemy>();
            shot.art.localScale=new Vector3(.47f,.43f,2.45f);
            Box(shot.art,stone,Gold,Vector3.forward*.48f,new Vector3(1.7f,.85f,.28f),0);
        }

        public void Melody(Vector3 origin,CombatEnemy target,int damage)
        {
            var shot=AddShot(origin,Flat(target.transform.position-origin).normalized,false,Purple,GameData.Lyre.width,GameData.Lyre.speed,damage);
            shot.attack=Player.LastAttack;
            shot.homing=true;
            shot.target=target;
            shot.art.localScale=Vector3.one*.38f;
        }

        Shot AddShot(Vector3 from, Vector3 aim, bool hostile, Color color, float width, float speed, int damage)
        {
            var art = Box(actors, stone, color, Vector3.zero, new Vector3(width,.21f,width > 1 ? .35f : .8f));
            art.position = from + Vector3.up * .68f;
            art.rotation = Quaternion.LookRotation(aim);
            var shot=new Shot { art=art,hostile=hostile,velocity=aim*speed,time=GameData.Projectiles.lifetime,width=width,damage=damage };
            shots.Add(shot);
            return shot;
        }

        void TickShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                if(s.homing)
                {
                    if(!s.target || !s.target.Targetable)
                    {
                        Destroy(s.art.gameObject);
                        shots.RemoveAt(i);
                        continue;
                    }
                    var heading=Flat(s.target.transform.position-s.art.position);
                    if(heading.sqrMagnitude>.0001f) s.velocity=heading.normalized*GameData.Lyre.speed;
                }
                if ((s.homing || s.pierced!=null) && (s.trail-=dt)<=0)
                {
                    s.trail=.032f;
                    Flash(s.art.position,Vector3.one*(s.homing?.19f:.3f),s.homing?Purple:Ice,.11f);
                }
                Vector3 start = s.art.position, step = s.velocity * dt;
                var dir = s.velocity.normalized;
                bool spent = (s.time -= dt) <= 0;
                float distance = step.magnitude;
                if (Physics.Raycast(start, dir, out var wall, distance, Walls))
                {
                    distance = wall.distance;
                    spent = true;
                }
                // Swept segment keeps fast shots reliable at low frame rates.
                bool Touches(Vector3 target, float radius)
                {
                    var v = Flat(target - start);
                    float along = Mathf.Clamp(Vector3.Dot(v, dir), 0, distance);
                    var side = Vector3.Cross(Vector3.up, dir);
                    v -= side * Mathf.Clamp(Vector3.Dot(v, side), -s.width * .5f, s.width * .5f);
                    return (v - dir * along).sqrMagnitude <= radius * radius && !Blocked(Flat(start), Flat(target - start));
                }
                if(s.hostile && !s.wave && !spent && Player.Deflect(Flat(start-Player.transform.position)) &&
                    !Blocked(Player.transform.position,Flat(start-Player.transform.position)))
                {
                    if(Player.Reflecting)
                    {
                        s.hostile=false;
                        s.velocity=-s.velocity;
                        s.attack=Player.LastAttack;
                        s.art.rotation=Quaternion.LookRotation(s.velocity);
                        Paint(s.art,Gold);
                        Flash(start,Vector3.one*.34f,Gold,.1f);
                        continue;
                    }
                    Destroy(s.art.gameObject);
                    shots.RemoveAt(i);
                    continue;
                }
                if (s.hostile)
                {
                    if (Touches(Player.transform.position, GameData.Projectiles.hero))
                    {
                        if (s.width <= 1 || !IsSafe(Player.transform.position)) Player.Hit(s.damage,dir,!s.wave);
                        spent = true;
                    }
                }
                else
                {
                    CombatEnemy first = null;
                    float closest = float.MaxValue;
                    foreach (var e in enemies)
                    {
                        if (!e.Targetable || !Touches(e.transform.position, e.Boss ? GameData.Projectiles.boss : GameData.Projectiles.enemy)) continue;
                        if(s.homing && e!=s.target) continue;
                        if(s.pierced!=null)
                        {
                            if(s.pierced.Add(e)) e.Damage(s.damage,dir*GameData.SunBow.piercePush,false,true,Contact.Piercer,s.attack);
                            continue;
                        }
                        float d = (e.transform.position - start).sqrMagnitude;
                        if (d < closest) { first = e; closest = d; }
                    }
                    if (first)
                    {
                        if(!s.bolt || AcceptBolt(first,s.attack))
                            first.Damage(s.damage,dir*GameData.Projectiles.push,false,!s.homing && !s.bolt && s.attack.model!=14,s.homing?Contact.Music:Contact.Arrow,s.attack);
                        spent = true;
                    }
                }
                if (spent)
                {
                    Destroy(s.art.gameObject);
                    shots.RemoveAt(i);
                }
                else s.art.position += step;
            }
        }

        public void Flash(Vector3 p, Vector3 size, Color c, float life)
        {
            var t = Box(actors, stone, c, Vector3.zero, size);
            t.position = p;
            Destroy(t.gameObject, life);
        }
        public void Ring(Vector3 p, float radius, Color c, float time = .23f)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 15;
                var t = Box(actors, stone, c, Vector3.zero, new Vector3(.2f * radius,.045f,.075f), angle);
                t.position = p + Turn(Vector3.forward, angle) * radius + Vector3.up * .1f;
                Destroy(t.gameObject, time);
            }
        }
    }
}
