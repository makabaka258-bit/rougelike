using System;
using Apollo.Combat;
using UnityEngine;

namespace Apollo.Rooms
{
    [RequireComponent(typeof(CombatRoom), typeof(CourtView), typeof(RunHud))]
    public sealed class TwoRoomRun : MonoBehaviour
    {
        public enum Phase { Fighting, GateOpen, Fallen, Complete }

        public CombatRoom Combat { get; private set; }
        public Phase State { get; private set; }
        public int Coins { get; private set; }
        public int Attempt { get; private set; }
        public bool BossRoom => Combat.Current.bossId == "poseidon";
        public bool AtGate => State == Phase.GateOpen &&
            Mathf.Abs(Combat.Player.transform.position.x) <= 1.55f &&
            Combat.Player.transform.position.z >= 5.35f;

        CourtView court;
        float respawnAt;
        string runId;

        void Start()
        {
            court = GetComponent<CourtView>();
            Combat = GetComponent<CombatRoom>();
            Combat.InputSource = new CourtInput(Combat, Combat.InputSource);
            Combat.Resolved += Settle;
            Restart();
        }

        void OnDestroy()
        {
            if (Combat) Combat.Resolved -= Settle;
        }

        // Rotate only the keyboard axes. MouseCombatInput already projects the cursor onto the floor.
        public sealed class CourtInput : ICombatInput
        {
            readonly CombatRoom room;
            readonly ICombatInput source;

            public CourtInput(CombatRoom room, ICombatInput source)
            {
                this.room = room;
                this.source = source;
            }

            public CombatInput Read(Camera camera, Vector3 origin)
            {
                var frame = source.Read(camera, origin);
                var forward = camera.transform.forward;
                frame.move = camera.transform.right * frame.move.x + Blocks.Flat(forward).normalized * frame.move.z;
                // The A05 camera-kick correction only runs for an unwrapped MouseCombatInput.
                if (source is MouseCombatInput)
                {
                    var kick = room.AppliedKick;
                    frame.aim -= Blocks.Flat(kick - forward * (kick.y / forward.y));
                }
                return frame;
            }
        }

        public void Restart()
        {
            Attempt++;
            runId = Guid.NewGuid().ToString("N");
            Coins = 0;
            Enter(false, 100, Weapon.Crescent);
        }

        void Enter(bool boss, int health, Weapon weapon)
        {
            var request = new RoomRequest
            {
                runId = runId,
                roomId = boss ? "tide-sanctum" : "sun-court",
                settlementId = Guid.NewGuid().ToString("N"),
                bounds = new Rect(-11, -7, 22, 14),
                spawn = new Vector3(0, 0, -4),
                weapon = weapon, health = health,
                bossId = boss ? "poseidon" : null,
                enemies = boss
                    ? new[] { new EnemySpawn(EnemyKind.TideKeeper, 0, 3.5f) }
                    : new[] { new EnemySpawn(EnemyKind.Pursuer, -4, 2),
                              new EnemySpawn(EnemyKind.Pursuer, 4, 2),
                              new EnemySpawn(EnemyKind.Oracle, 0, 4.5f) }
            };
            State = Phase.Fighting;
            court.Prepare(Combat, boss);
            Combat.Begin(request);
            // High frame rates can put a walking step below the prefab's 1 mm threshold.
            Combat.Player.GetComponent<CharacterController>().minMoveDistance = 0;
            Combat.Waiting = true;
            Combat.WaitForRelease = Input.GetMouseButton(0);
        }

        // Each visit can leave Fighting only once. Reject stale results even after a restart.
        void Settle(CombatResult result)
        {
            var visit = Combat.Current;
            if (State != Phase.Fighting || !Combat.Finished || result.runId != runId ||
                result.roomId != visit.roomId || result.settlementId != visit.settlementId) return;
            if (result.died)
            {
                State = Phase.Fallen;
                respawnAt = Time.unscaledTime + 1.5f;
                return;
            }
            if (!result.cleared) return;
            State = BossRoom ? Phase.Complete : Phase.GateOpen;
            Coins += BossRoom ? 60 : 20;
            if (!BossRoom) court.OpenGate();
        }

        public bool TryEnterGate()
        {
            if (!AtGate) return false;
            Enter(true, Combat.Player.Life, Combat.Player.Equipped);
            return true;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.R) ||
                (State == Phase.Fallen && Time.unscaledTime >= respawnAt))
            {
                Restart();
                return;
            }
            if (State != Phase.GateOpen) return;

            // CombatRoom stops reading controls after resolution. Keep the same motor for the walk out.
            var input = Combat.InputSource.Read(Combat.view, Combat.Player.transform.position);
            Combat.Player.Tick(Mathf.Min(.05f, Time.deltaTime),
                new CombatInput { move = input.move, aim = input.aim });
            if (input.interact) TryEnterGate();
        }
    }
}
