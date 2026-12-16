using System;
using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Combat
{
    // Test fixture only. B's rooms use CombatRoom directly, without training keys.
    [RequireComponent(typeof(CombatRoom))]
    public sealed partial class TrainingHall : MonoBehaviour
    {
        public CombatRoom Room { get; private set; }
        public int Mode { get; private set; }
        public bool Returned { get; private set; }
        public bool HarmonyEquipped { get; private set; } = true;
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
            valid &= hero.Charges==2 && Room.Sound!=null;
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
            Room.Waiting=false;
            Room.Duel.SetOpeningWave(30,4);
            for (int i=0;i<130;i++) Room.Advance(.025f);
            valid &= Room.Duel.Boss.Echoes==1 && Room.Player.Life<100;
            Room.Duel.Boss.Damage(1200,Vector3.zero,contact:Contact.Hazard);
            // Crossing half health must finish the wall, insert a non-arena move and then flood.
            bool spacer=false;
            for(int i=0;i<480 && Room.Duel.CurrentMove!=PoseidonDuel.Move.Atlantis;i++)
            {
                Room.Advance(.025f);
                if(Room.Duel.CurrentMove!=PoseidonDuel.Move.Wall &&
                   Room.Duel.CurrentMove!=PoseidonDuel.Move.Atlantis) spacer=true;
            }
            valid &= spacer && Room.Duel.CurrentMove==PoseidonDuel.Move.Atlantis;
            Room.Duel.Boss.Damage(5000,Vector3.zero);
            Room.ResolveIfDone();
            valid &= Room.Finished && Returned;
            StartPractice(1);
            Room.Waiting=false;
            Room.Duel.SetOpeningWave(-30,4);
            Room.Advance(.025f);
            valid &= !Room.Duel.Boss.HasEcho && Room.Cast(0,Vector3.zero);
            for(int i=0;i<95;i++) Room.Advance(.025f);
            valid &= Room.Duel.Boss.Life<Room.Duel.Boss.MaxLife && Room.Player.Life==100;
            StartPractice(2);
            yield return null;
            valid &= Room.Cast(0, Vector3.zero) && Room.Cast(1, Vector3.zero) && Room.FogCount == 7;
            Room.Simulate(.02f,new CombatInput{move=Vector3.forward,dodge=true});
            valid &= Room.Player.Charges==1 && Room.Player.Dashing;
            ToggleTuning();
            valid &= Room.Paused;
            ToggleTuning();
            valid &= !Room.Paused;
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
                request.bossId = "poseidon";
                if (Returned && HarmonyEquipped) request.powers = new[] { Power.Harmony };
                request.powerReturned = Returned;
            }
            if (mode == 2)
            {
                request.powers = new[] { Power.Plague, Power.Harmony, Power.Purify };
                request.pools = new Vector3[7];
                for (int i = 0; i < 7; i++) request.pools[i] = Vector3.right * (i - 3) * 2;
            }
            Room.Begin(request);
            if (mode==1) BuildCoast();
            Room.AppliedKick=lastKick=Vector3.zero;
            lead=Vector3.zero;
            Room.view.transform.position = cameraOffset + (mode == 0 ? request.spawn : Vector3.zero);
            Room.Waiting = true;
            Outcome = "";
        }

        void BuildCoast()
        {
            var shore=Group(Room.Player.transform.parent,"Outer sea",Vector3.zero);
            Box(shore,Room.stone,Hex("10263E"),Vector3.down*1.16f,new Vector3(70,.25f,40));
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=0;j<11;j++)
                {
                    float x=(12.35f+j*.92f)*i;
                    float z=7.4f*Mathf.Sin(j*2.14f+i);
                    Box(shore,Room.stone,Hex("17445B"),new Vector3(x,-.98f,z),new Vector3(.9f,.08f,9+j%4),0);
                    Box(shore,Room.stone,Hex("246379"),new Vector3(x,-.88f,z),new Vector3(.16f,.04f,1.5f+j%4),0);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    var at=new Vector3(i*13.45f,-1,j*5.15f);
                    Box(shore,Room.stone,Hex("101B34"),at, new Vector3(2.3f,1.2f,2.3f),45);
                    Box(shore,Room.stone,Hex("263654"),at+Vector3.up, new Vector3(1.25f,2.6f,1.25f),45);
                    Box(shore,Room.stone,Hex("AE8857"),at+Vector3.up*2.26f,new Vector3(1.5f,.14f,1.5f),45);
                    Box(shore,Room.stone,Ice,at+Vector3.up*2.62f,Vector3.one*.48f,45);
                }
            }
        }

        void OnResolved(CombatResult result)
        {
            if (result.cleared && Mode == 1 && result.bossId == "poseidon" && Room.Duel != null && !Returned)
            {
                Returned = HarmonyEquipped = true;
                Outcome = "夺回琴律 · 复战按 1 反制";
                return;
            }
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

        Vector3 lastKick,lead;
        void LateUpdate()
        {
            var cam = Room.view;
            cam.orthographicSize = Mode == 0 ? Mathf.Max(9.4f, 11f / cam.aspect) : Mathf.Max(9.1f, 13.3f / cam.aspect);
            cam.transform.position-=lastKick;
            if (Mode == 0)
            {
                var desired=Room.Player.Movement*.74f+Room.Player.Aim*.43f;
                if(Room.Waiting) desired=Vector3.zero;
                if(!Room.Paused) lead=Vector3.Lerp(lead,desired,1-Mathf.Exp(-6*Time.deltaTime));
                Vector3 target = cameraOffset + Room.Player.transform.position + lead;
                cam.transform.position = Vector3.Lerp(cam.transform.position, target, 1 - Mathf.Exp(-10 * Time.deltaTime));
            }
            else cam.transform.position=cameraOffset;
            Room.AppliedKick=lastKick=Room.Finished ? Vector3.zero : Room.CameraKick;
            cam.transform.position+=lastKick;
        }

        public void ToggleMap()
        {
            Survey = !Survey;
            Room.Paused = Survey;
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.F4)) ToggleTuning();
            if(TuningOpen) return;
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
            if (Mode == 1 && Returned && Input.GetKeyDown(KeyCode.H))
            {
                HarmonyEquipped = !HarmonyEquipped;
                Room.SetPowers(HarmonyEquipped ? new[]{ Power.Harmony } : Array.Empty<Power>());
            }
            if (Room.Finished || Survey) return;
            if (Mode == 2 && Input.GetKeyDown(KeyCode.T)) Room.ToggleChannel();
            if (Waiting && Input.GetKeyDown(KeyCode.Return)) Room.Waiting=false;
        }
    }
}
