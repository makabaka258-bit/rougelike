using System;
using UnityEngine;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public enum Weapon { Crescent, Lyre, Eclipse, Dawn, Helios, Sky, Titan, Muse }
    public enum EnemyKind { Pursuer, Oracle, TideKeeper, Tentacle, Coral, Bubble }
    public enum Power { Plague, Harmony, Purify }

    [Serializable]
    public struct EnemySpawn
    {
        public EnemyKind kind;
        public Vector3 at;
        public EnemySpawn(EnemyKind kind, float x, float z)
        {
            this.kind = kind;
            at = new Vector3(x, 0, z);
        }
    }

    // One settlement ID per room visit, supplied by the run owner.
    public sealed class RoomRequest
    {
        public string runId, roomId, settlementId, bossId;
        public Rect bounds;
        public Vector3 spawn;
        public Weapon weapon;
        public int health = GameData.Hero.maxHealth;
        public EnemySpawn[] enemies;
        public bool powerReturned;
        public Power[] powers = Array.Empty<Power>();
        public Vector3[] pools = Array.Empty<Vector3>();
    }

    public readonly struct CombatResult
    {
        public readonly string runId, roomId, settlementId, bossId;
        public readonly bool cleared, died;
        public readonly int health;
        public CombatResult(RoomRequest room, int life)
        {
            runId = room.runId;
            roomId = room.roomId;
            settlementId = room.settlementId;
            bossId = room.bossId;
            health = life;
            died = life <= 0;
            cleared = !died;
        }
    }
}
