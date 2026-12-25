using UnityEngine;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    // Aim is a world-space offset from the player, including cursor distance.
    // A stick adapter can supply direction * virtual cursor distance and cycle = +/-1.
    public struct CombatInput
    {
        public Vector3 move, aim;
        public bool walk;
        public bool attackDown, stick, attack, special, specialDown, specialUp, dodge, morph, interact, swap;
        public int cycle, power;
    }

    public interface ICombatInput
    {
        CombatInput Read(Camera camera, Vector3 origin);
    }

    public sealed class MouseCombatInput : ICombatInput
    {
        public CombatInput Read(Camera camera, Vector3 origin)
        {
            var ray = camera.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, origin);
            Vector3 aim = plane.Raycast(ray, out float d) ? ray.GetPoint(d)-origin : Vector3.zero;
            int Axis(KeyCode pos, KeyCode neg) => (Input.GetKey(pos)?1:0)-(Input.GetKey(neg)?1:0);
            return new CombatInput
            {
                move = new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S)),
                walk = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                aim = aim, attack = Input.GetMouseButton(0), attackDown = Input.GetMouseButtonDown(0),
                special = Input.GetMouseButton(1), specialDown = Input.GetMouseButtonDown(1),
                specialUp = Input.GetMouseButtonUp(1), dodge = Input.GetKeyDown(KeyCode.Space),
                morph = Input.GetKeyDown(KeyCode.Q), interact = Input.GetKeyDown(KeyCode.E),
                swap = Input.GetKeyDown(KeyCode.Tab), cycle = System.Math.Sign(Input.mouseScrollDelta.y),
                power = Input.GetKeyDown(KeyCode.Alpha1)?1:Input.GetKeyDown(KeyCode.Alpha2)?2:
                        Input.GetKeyDown(KeyCode.Alpha3)?3:0
            };
        }
    }

    public sealed class TargetSelector
    {
        public static float Range => GameData.Lyre.range;
        public CombatEnemy Selected { get; private set; }
        Vector3 anchor;
        bool pinned;
        public void Clear() { Selected = null; pinned = false; }
        public void Update(CombatRoom room, Vector3 origin, Vector3 aim, int cycle)
        {
            var enemies = room.Enemies;
            bool Valid(CombatEnemy e)
            {
                if (!e || !e.Targetable) return false;
                var offset = Blocks.Flat(e.transform.position-origin);
                return offset.sqrMagnitude <= Range*Range && !room.Blocked(origin,offset);
            }
            var pointer = origin + aim;
            if (!Valid(Selected) || (pointer-anchor).sqrMagnitude > GameData.Lyre.unlockSq) pinned = false;
            if (!pinned)
            {
                float best = float.PositiveInfinity;
                Selected = null;
                foreach (var e in enemies)
                {
                    if (!Valid(e)) continue;
                    float score = Blocks.Flat(e.transform.position-pointer).sqrMagnitude;
                    if (score >= best) continue;
                    best = score;
                    Selected = e;
                }
            }
            if (cycle == 0 || !Selected) return;
            int index = 0;
            while (index < enemies.Count && enemies[index] != Selected) index++;
            for (int n=1; n<=enemies.Count; n++)
            {
                var e = enemies[(index+n*System.Math.Sign(cycle)+enemies.Count)%enemies.Count];
                if (!Valid(e)) continue;
                Selected = e;
                pinned = true;
                anchor = pointer;
                return;
            }
        }
    }
}
