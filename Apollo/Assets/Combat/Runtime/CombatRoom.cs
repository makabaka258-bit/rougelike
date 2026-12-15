using System;
using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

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
        public TrainingMap Navigation { get; set; }
        public bool Paused { get; set; }
        public bool Waiting { get; set; }
        readonly List<CombatEnemy> enemies = new();
        Transform actors;
        public ICombatInput InputSource { get; set; } = new MouseCombatInput();
        public event Action SwapRequested;
        public float HitStop { get; private set; }
        float shake;
        public Vector3 CameraKick => Paused ? Vector3.zero :
            new Vector3(Mathf.Sin(Time.time*153),Mathf.Cos(Time.time*127),0)*shake;
        public void Impact(Vector3 point,int damage,bool incoming=false)
        {
            bool heavy = incoming || damage>=28;
            HitStop=Mathf.Max(HitStop,heavy?.065f:.03f);
            shake=Mathf.Max(shake,heavy?.16f:.07f);
            for(int i=0;i<6;i++)
                Flash(point+Vector3.up*.82f+Turn(Vector3.forward,60*i)*.52f,
                    Vector3.one*(heavy?.17f:.105f),incoming?Rose:White,.12f);
        }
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
            if (actors)
            {
                actors.gameObject.SetActive(false);
                Destroy(actors.gameObject);
            }
            Current = request;
            Finished = Paused = Waiting = false;
            enemies.Clear();
            shots.Clear();
            HitStop=shake=0;
            Array.Clear(cooldown, 0, 3);
            actors = Group(transform, "Encounter", Vector3.zero);
            Player = Instantiate(playerPrefab, request.spawn, Quaternion.identity, actors);
            Player.Initialize(this, request.weapon, request.health, ConfigureWeapons);
            foreach (var info in request.enemies)
            {
                var t = Group(actors, info.kind.ToString(), Vector3.zero);
                t.position = info.at;
                t.gameObject.layer = 2;
                var enemy = t.gameObject.AddComponent<CombatEnemy>();
                enemy.Initialize(this, info.kind, request.powerReturned);
                enemies.Add(enemy);
            }
            PrepareWater(request.pools);
            Physics.SyncTransforms();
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
            Simulate(Time.deltaTime,InputSource.Read(view,Player.transform.position));
        }

        public void Simulate(float elapsed,CombatInput input)
        {
            if (!Player || Finished || Paused) return;
            if(Waiting)
            {
                if(input.swap) { SwapRequested?.Invoke(); input.swap=false; }
                if(!input.attack && !input.specialDown && !input.special && !input.dodge &&
                   input.move.sqrMagnitude<.01f && input.power==0 && !input.morph && !input.interact) return;
                Waiting=false;
            }
            Player.TickBuff(elapsed);
            shake=Mathf.MoveTowards(shake,0,elapsed*.92f);
            if (HitStop > 0)
            {
                Player.Buffer(input);
                HitStop=Mathf.Max(0,HitStop-elapsed);
                return;
            }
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
            Navigation?.RouteTo(Player.transform.position);
            TickWater(dt);
            foreach (var e in enemies) e.Tick(dt);
            TickShots(dt);
            ResolveIfDone();
        }

        public void ResolveIfDone()
        {
            if (Finished || !Player) return;
            if (Player.Life > 0 && enemies.Exists(e => e.Life > 0)) return;
            Finished = true;
            Resolved?.Invoke(new CombatResult(Current, Player.Life));
        }

        public bool Blocked(Vector3 origin, Vector3 delta) =>
            Physics.Raycast(origin + Vector3.up * .8f, delta.normalized, delta.magnitude, Walls, QueryTriggerInteraction.Ignore);

        public int Sweep(Vector3 aim, float reach, int damage, bool mark, float push, float arc=144, bool pull=false)
        {
            int hits = 0;
            var p = Player.transform.position;
            float cosine=Mathf.Cos(arc*.5f*Mathf.Deg2Rad);
            int count=Mathf.CeilToInt(arc/8);
            for(int i=0;i<=count;i++)
            {
                var dir=Turn(aim,arc*((float)i/count-.5f));
                if(!Blocked(p,dir*reach))
                    Flash(p+dir*reach+Vector3.up*.33f,new Vector3(.19f,.085f,.19f),pull?Purple:mark?Gold:Ice,.13f);
            }
            foreach (var e in enemies)
            {
                var v = Flat(e.transform.position - p);
                if (e.Life == 0 || v.magnitude > reach || Vector3.Dot(v.normalized, aim) < cosine || Blocked(p, v)) continue;
                e.Damage(damage, v.normalized * push, mark);
                if(pull && e.Life>0)
                    e.PullTo(p+aim*(e.Boss?1.35f:1.08f)+Vector3.Cross(Vector3.up,aim)*
                        Mathf.Clamp(Vector3.Dot(v,Vector3.Cross(Vector3.up,aim))*.25f,-1,1));
                hits++;
            }
            return hits;
        }

        public void Pulse(float reach, int damage)
        {
            var p = Player.transform.position;
            Ring(p, reach, Purple);
            foreach (var e in enemies)
            {
                var v = Flat(e.transform.position - p);
                if (v.magnitude <= reach && !Blocked(p, v)) e.Damage(damage, v.normalized * 1.25f);
            }
        }

        sealed class Shot
        {
            public Transform art;
            public Vector3 velocity;
            public float time, width;
            public bool hostile, homing;
            public float trail;
            public CombatEnemy target;
            public HashSet<CombatEnemy> pierced;
            public int damage;
        }
        readonly List<Shot> shots = new();

        public void Shoot(Vector3 from, Vector3 aim, float power, bool hostile)
        {
            AddShot(from, aim, hostile, hostile ? Rose : Gold, .16f, hostile ? 7 : 18 + power * 8,
                    hostile ? 12 : 19 + Mathf.RoundToInt(power * 38));
        }
        public void Wave(Vector3 from, Vector3 aim, bool echo)
        {
            AddShot(from, aim, true, echo ? Purple : Ice, 3.6f, 8.6f, 17);
        }
        public void Arrow(Vector3 origin,Vector3 direction,int damage,bool giant)
        {
            var shot=AddShot(origin,direction,false,giant?Ice:Gold,giant?.84f:.16f,giant?24:21,damage);
            if(!giant) return;
            shot.pierced=new HashSet<CombatEnemy>();
            shot.art.localScale=new Vector3(.47f,.43f,2.45f);
            Box(shot.art,stone,Gold,Vector3.forward*.48f,new Vector3(1.7f,.85f,.28f),0);
        }

        public void Melody(Vector3 origin,CombatEnemy target,int damage)
        {
            var shot=AddShot(origin,Flat(target.transform.position-origin).normalized,false,Purple,.28f,14,damage);
            shot.homing=true;
            shot.target=target;
            shot.art.localScale=Vector3.one*.38f;
        }

        Shot AddShot(Vector3 from, Vector3 aim, bool hostile, Color color, float width, float speed, int damage)
        {
            var art = Box(actors, stone, color, Vector3.zero, new Vector3(width,.21f,width > 1 ? .35f : .8f));
            art.position = from + Vector3.up * .68f;
            art.rotation = Quaternion.LookRotation(aim);
            var shot=new Shot { art=art,hostile=hostile,velocity=aim*speed,time=2.7f,width=width,damage=damage };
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
                    if(!s.target || s.target.Life<=0)
                    {
                        Destroy(s.art.gameObject);
                        shots.RemoveAt(i);
                        continue;
                    }
                    var heading=Flat(s.target.transform.position-s.art.position);
                    if(heading.sqrMagnitude>.0001f) s.velocity=heading.normalized*14;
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
                if (s.hostile)
                {
                    if (Touches(Player.transform.position, .44f))
                    {
                        if (s.width <= 1 || !IsSafe(Player.transform.position)) Player.Hit(s.damage,dir);
                        spent = true;
                    }
                }
                else
                {
                    CombatEnemy first = null;
                    float closest = float.MaxValue;
                    foreach (var e in enemies)
                    {
                        if (e.Life <= 0 || !Touches(e.transform.position, e.Boss ? .7f : .48f)) continue;
                        if(s.homing && e!=s.target) continue;
                        if(s.pierced!=null)
                        {
                            if(s.pierced.Add(e)) e.Damage(s.damage,dir*.82f,false,true);
                            continue;
                        }
                        float d = (e.transform.position - start).sqrMagnitude;
                        if (d < closest) { first = e; closest = d; }
                    }
                    if (first)
                    {
                        first.Damage(s.damage, dir * .22f, false, !s.homing);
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
