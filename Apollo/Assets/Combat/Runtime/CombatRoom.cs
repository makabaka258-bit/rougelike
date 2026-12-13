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
        public event Action Interacted;
        public RoomRequest Current { get; private set; }
        public TrainingMap Navigation { get; set; }
        public bool Paused { get; set; }
        readonly List<CombatEnemy> enemies = new();
        Transform actors;
        Vector3 cursor;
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
            Finished = Paused = false;
            enemies.Clear();
            shots.Clear();
            Array.Clear(cooldown, 0, 3);
            actors = Group(transform, "Encounter", Vector3.zero);
            Player = Instantiate(playerPrefab, request.spawn, Quaternion.identity, actors);
            Player.Initialize(this, request.weapon, request.health);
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
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var ray = view.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, Player.transform.position);
            if (plane.Raycast(ray, out var d)) cursor = ray.GetPoint(d);
            var move = new Vector3((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), 0,
                                   (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            Player.Tick(dt, move, cursor - Player.transform.position, Input.GetKeyDown(KeyCode.Space),
                        Input.GetKeyDown(KeyCode.Q) || Input.GetMouseButtonDown(1),
                        Input.GetMouseButton(0), Input.GetMouseButtonUp(0));
            for (int i = 0; i < Current.powers.Length; i++)
            {
                cooldown[i] -= dt;
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) Cast(i, cursor);
            }
            Advance(dt);
            if (!Finished && Input.GetKeyDown(KeyCode.E)) Interacted?.Invoke();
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

        public int Sweep(Vector3 aim, float reach, int damage, bool mark, float push)
        {
            int hits = 0;
            var p = Player.transform.position;
            for (int i = -8; i <= 8; i++)
                Flash(p + Turn(aim, i * 9) * reach + Vector3.up * .33f,
                    new Vector3(.19f,.085f,.19f), mark ? Gold : Ice, .13f);
            foreach (var e in enemies)
            {
                var v = Flat(e.transform.position - p);
                if (e.Life == 0 || v.magnitude > reach || Vector3.Dot(v.normalized, aim) < .3f || Blocked(p, v)) continue;
                e.Damage(damage, v.normalized * push, mark);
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
            public bool hostile;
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
        void AddShot(Vector3 from, Vector3 aim, bool hostile, Color color, float width, float speed, int damage)
        {
            var art = Box(actors, stone, color, Vector3.zero, new Vector3(width,.21f,width > 1 ? .35f : .8f));
            art.position = from + Vector3.up * .68f;
            art.rotation = Quaternion.LookRotation(aim);
            shots.Add(new Shot { art = art, hostile = hostile, velocity = aim * speed, time = 2.7f,
                                 width = width, damage = damage });
        }

        void TickShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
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
                        if (s.width <= 1 || !IsSafe(Player.transform.position)) Player.Hit(s.damage);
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
                        float d = (e.transform.position - start).sqrMagnitude;
                        if (d < closest) { first = e; closest = d; }
                    }
                    if (first)
                    {
                        first.Damage(s.damage, dir * .22f, false, true);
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
        public void Lane(Vector3 origin, Vector3 direction, float width, float duration)
        {
            var side = Vector3.Cross(Vector3.up, direction);
            for (int i = -1; i <= 1; i += 2)
            {
                var t = Box(actors, stone, Rose, Vector3.zero, new Vector3(.055f,.055f,10));
                t.rotation = Quaternion.LookRotation(direction);
                t.position = origin + direction * 5 + side * (width * i * .5f) + Vector3.up * .1f;
                Destroy(t.gameObject, duration);
            }
        }
    }
}
