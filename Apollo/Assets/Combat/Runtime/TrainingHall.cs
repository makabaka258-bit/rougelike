using System;
using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    // Test fixture only. B's rooms use CombatRoom directly, without training keys.
    [RequireComponent(typeof(CombatRoom))]
    public sealed class TrainingHall : MonoBehaviour
    {
        public CombatRoom Room { get; private set; }
        public int Mode { get; private set; }
        public bool Returned { get; private set; }
        public bool Waiting => Room.Waiting;
        public string Outcome { get; private set; }
        Weapon weapon;
        public TrainingMap Map { get; private set; }
        public bool Survey { get; private set; }
        GameObject sanctuary;
        int seed;
        Vector3 cameraOffset;
        void OnDestroy()
        {
            if (Map != null && Map.root) Map.Dispose();
        }
        public void Start()
        {
            Room = GetComponent<CombatRoom>();
            sanctuary = GameObject.Find("Sanctuary");
            seed = UnityEngine.Random.Range(1000,10000);
            cameraOffset = Room.view.transform.position;
            Room.Resolved += OnResolved;
            Room.Interacted += UseAltar;
            Room.SwapRequested += Swap;
            StartPractice(0);
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-verifyTraining") >= 0)
                StartCoroutine(VerifyBuild());
        }

        // Make a packaged Windows Player able to check its own assets without Editor APIs.
        System.Collections.IEnumerator VerifyBuild()
        {
            yield return null;
            bool valid = Map.Walkable == Map.Connected && Room.Enemies.Count == 15 &&
                Room.Player.forms.Length >= 4 && Room.Player.TransformWeapon();
            var hero=Room.Player;
            hero.Tick(.02f,new CombatInput{aim=Vector3.forward,specialDown=true,special=true});
            valid &= hero.Phase==AttackPhase.Charging;
            hero.Tick(.1f,new CombatInput{aim=Vector3.forward,specialUp=true});
            valid &= hero.Phase==AttackPhase.Active;
            StartPractice(1);
            yield return null;
            valid &= Room.Enemies.Count == 1 && Room.Enemies[0].HasEcho;
            Room.Player.Equip(Weapon.Lyre);
            Room.Player.TransformWeapon();
            Room.Player.Tick(.2f,new CombatInput{aim=Vector3.forward,specialDown=true});
            valid &= Room.Player.BuffCooldown==20 && Room.Player.Target==Room.Enemies[0];
            StartPractice(2);
            yield return null;
            valid &= Room.Cast(0, Vector3.zero) && Room.Cast(1, Vector3.zero) && Room.FogCount == 7;
            Debug.Log(valid ? "PASS Apollo Player" : "FAIL Apollo Player");
            Application.Quit(valid ? 0 : 1);
        }

        public void StartPractice(int mode)
        {
            Mode = mode;
            Survey = false;
            sanctuary.SetActive(mode != 0);
            if (Map == null) Map = new TrainingMap(Room.stone, seed);
            Map.root.gameObject.SetActive(mode == 0);
            Room.Navigation = mode == 0 ? Map : null;
            var tests = new[] { new EnemySpawn(EnemyKind.Pursuer,-4,3),
                new EnemySpawn(EnemyKind.Pursuer,4,3), new EnemySpawn(EnemyKind.Oracle,0,5) };
            var request = new RoomRequest
            {
                runId = "training", roomId = "hall-" + mode, settlementId = Guid.NewGuid().ToString("N"),
                spawn = new Vector3(0,0,-3.6f), bounds = new Rect(-11,-7,22,14), weapon = weapon,
                enemies = tests
            };
            if (mode == 0)
            {
                request.bounds = new Rect(-33,-25,66,50);
                request.enemies = Map.spawns.ToArray();
            }
            if (mode == 1)
            {
                request.enemies = new[] { new EnemySpawn(EnemyKind.TideKeeper,0,3.5f) };
                request.bossId = "test-tide";
                request.powerReturned = Returned;
            }
            if (mode == 2)
            {
                request.powers = new[] { Power.Plague, Power.Harmony, Power.Purify };
                request.pools = new Vector3[7];
                for (int i = 0; i < 7; i++) request.pools[i] = Vector3.right * (i - 3) * 2;
            }
            Room.Begin(request);
            lastKick=Vector3.zero;
            Room.view.transform.position = cameraOffset + (mode == 0 ? request.spawn : Vector3.zero);
            Room.Waiting = true;
            Outcome = "";
        }

        void OnResolved(CombatResult result)
        {
            if (result.cleared && Mode == 1) Returned = true;
            Outcome = result.died ? "阿波罗阵亡" : "试炼完成";
        }

        void UseAltar()
        {
            if (Vector3.Distance(Room.Player.transform.position, new Vector3(0,0,-5.8f)) < 1.85f)
                Swap();
        }
        void Swap()
        {
            weapon = weapon == Weapon.Crescent ? Weapon.Lyre : Weapon.Crescent;
            Room.Player.Equip(weapon);
        }

        Vector3 lastKick;
        void LateUpdate()
        {
            var cam = Room.view;
            cam.orthographicSize = Mode == 0 ? Mathf.Max(9.4f, 11f / cam.aspect) : Mathf.Max(9.1f, 13.3f / cam.aspect);
            cam.transform.position-=lastKick;
            if (Mode == 0)
            {
                Vector3 target = cameraOffset + Room.Player.transform.position;
                cam.transform.position = Vector3.Lerp(cam.transform.position, target, 1 - Mathf.Exp(-10 * Time.deltaTime));
            }
            else cam.transform.position=cameraOffset;
            lastKick=Room.Finished ? Vector3.zero : Room.CameraKick;
            cam.transform.position+=lastKick;
        }

        public void ToggleMap()
        {
            Survey = !Survey;
            Room.Paused = Survey;
        }
        void Update()
        {
            if (Mode == 0 && Input.GetKeyDown(KeyCode.N))
            {
                Map.Dispose();
                Map = null;
                seed = seed == 9999 ? 1000 : seed + 1;
                StartPractice(0);
            }
            if (Mode == 0 && Input.GetKeyDown(KeyCode.M) && !Room.Finished) ToggleMap();
            if (Input.GetKeyDown(KeyCode.R)) StartPractice(Mode);
            if (Input.GetKeyDown(KeyCode.F1)) StartPractice(0);
            if (Input.GetKeyDown(KeyCode.F2)) StartPractice(1);
            if (Input.GetKeyDown(KeyCode.F3)) StartPractice(2);
            if (Input.GetKeyDown(KeyCode.B) && Mode == 1)
            {
                Returned = !Returned;
                StartPractice(1);
            }
            if (Room.Finished || Survey) return;
            if (Mode == 2 && Input.GetKeyDown(KeyCode.T)) Room.ToggleChannel();
            if (Waiting && Input.GetKeyDown(KeyCode.Return)) Room.Waiting=false;
        }
    }
}
