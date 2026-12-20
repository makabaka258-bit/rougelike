using System;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Vector3;
using Move = Apollo.Combat.PoseidonDuel.Move;

public static class PoseidonTacticsChecks
{
    [MenuItem("Apollo/Check A05 Poseidon tactics in Play Mode")]
    public static int Run()
    {
        var hall=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall) throw new Exception("Play TrainingHall first");
        var room=hall.Room;
        var rng=UnityEngine.Random.state;
        int count=0;
        void Expect(bool ok,string note)
        {
            if(!ok) throw new Exception("FAIL A05 "+note);
            count++;
        }
        PoseidonDuel Start(float z=-3.6f,bool returned=false)
        {
            room.Begin(new RoomRequest {
                runId="tactics",roomId="sea",bossId="check",settlementId=Guid.NewGuid().ToString(),
                spawn=forward*z,bounds=new Rect(-11,-7,22,14),powerReturned=returned,
                enemies=new[]{new EnemySpawn(EnemyKind.TideKeeper,0,3.5f)}
            });
            room.Duel.SetOpeningWave(0,4);
            return room.Duel;
        }
        void Step(float seconds)
        {
            for(int i=0;i<Mathf.RoundToInt(seconds*40);i++) room.Simulate(.025f,default);
        }
        void Damage(int amount)=>room.Duel.Boss.Damage(amount,zero,contact:Contact.Hazard);
        void Place(Vector3 dest)
        {
            room.Player.transform.position=dest;
            Physics.SyncTransforms();
        }

        try
        {
            hall.StartPractice(1);
            UnityEngine.Random.InitState(8192);
            Expect(PoseidonDuel.CheckWeights(100)==(80,20,0),"full weights");
            Expect(PoseidonDuel.CheckWeights(80)==(65,25,10),"80 weights");
            Expect(PoseidonDuel.CheckWeights(60)==(50,30,20),"60 weights");
            Expect(PoseidonDuel.CheckWeights(40)==(40,35,25),"40 weights");
            Expect(PoseidonDuel.CheckWeights(20)==(30,40,30),"20 weights");
            foreach(var item in new[]{
                (Move.Wall,100,15),(Move.Quake,90,12),(Move.Vortex,80,16),
                (Move.Columns,75,14),(Move.Beast,65,22),(Move.Atlantis,50,35),
                (Move.Strings,70,20),(Move.Symphony,40,30)})
            {
                var test=Start();
                if(item.Item1==Move.Symphony)
                {
                    test.Preview(Move.Wall);
                    test.Preview(Move.Quake);
                    test.Preview(Move.Combo);
                    Step(2.4f);
                }
                if(item.Item2<100)
                {
                    Damage((100-item.Item2)*24-1);
                    Expect(!test.CanChoose(item.Item1,5),"above gate "+item.Item1);
                    Damage(1);
                }
                Expect(test.CanChoose(item.Item1,5),"at gate "+item.Item1);
                test.Preview(item.Item1);
                Expect(Mathf.Abs(test.Remaining(item.Item1)-item.Item3)<.001f,"timer "+item.Item1);
                Step(.25f);
                Expect(!test.CanChoose(item.Item1,5) && test.Remaining(item.Item1)<item.Item3,"cooldown "+item.Item1);
            }

            var d=Start();
            Damage(1500);
            Expect(!d.CanChoose(Move.Symphony,5),"history is mandatory");
            Step(.1f);
            Expect(d.CurrentMove==Move.Wall && !d.CanChoose(Move.Atlantis,5),"opening precedes thresholds");
            d.Preview(Move.Quake);
            d.Preview(Move.Combo);
            Step(3.95f);
            Expect(d.CurrentMove==Move.Atlantis,"half health priority");
            Step(5.6f);
            Expect(d.Recovering && !d.CanChoose(Move.Symphony,5),"rest and arena guard");
            Step(1.65f);
            Expect(d.CurrentMove!=Move.Atlantis && d.CurrentMove!=Move.Symphony && !d.Recovering,"intervening attack");
            // Hold the test pilot alive through the entire spacer. A resolved loss blocks damage.
            bool immortal=room.Tools.Immortal;
            room.Tools.Immortal=true;
            try { Step(6.4f); }
            finally { room.Tools.Immortal=immortal; }
            Expect(!room.Finished && d.CurrentMove==Move.Symphony,"symphony priority after spacer");
            d.Boss.Damage(110,zero);
            Expect(d.Recovering && d.Caption=="交响中断","break recovery");
            Step(1.55f);
            Expect(d.Recovering,"full counterattack window");
            d=Start(-3.6f,true);
            Damage(2100);
            Expect(!d.CanChoose(Move.Strings,4) && !d.CanChoose(Move.Symphony,4),"permanent return");
            d.Preview(Move.Blades);
            d.Preview(Move.Blades);
            Expect(d.RepetitionBlocks(Move.Blades) && !d.RepetitionBlocks(Move.Rush),"repetition limit");

            d=Start(1);
            Step(.75f);
            Expect(d.CanChoose(Move.Spin,2.5f) && !d.CanChoose(Move.Spin,5),"close pressure only");
            d.Preview(Move.Spin);
            Step(.4f);
            Expect(room.Player.Life==100,"spin warning");
            Step(.6f);
            Expect(room.Player.Life==92,"spin contact once");
            d=Start();
            Expect(d.CanChoose(Move.Blades,7) && !d.CanChoose(Move.Blades,3),"ranged restriction");
            d.Preview(Move.Blades);
            Step(1.8f);
            Expect(room.Player.Life==94,"blade hit");
            d=Start();
            var origin=d.Boss.transform.position;
            d.Preview(Move.Surf);
            Step(1.65f);
            float length=Distance(origin,d.Boss.transform.position);
            Expect(length>4.9f && length<7.1f && room.Player.Life==90,"flank and slash");
            d=Start(-2.4f);
            d.Preview(Move.Undertow);
            Step(.95f);
            Expect(room.Player.Life==96 && Mathf.Abs(room.Player.transform.position.z-.6f)<.08f,"pull three units");
            Step(.65f);
            Expect(room.Player.Life==96,"dodge window before follow up");
            Step(.2f);
            Expect(room.Player.Life==87,"follow-up hit");

            d=Start();
            d.Preview(Move.Coral);
            Step(.95f);
            Expect(room.Enemies.Count==4 && room.Enemies[2].Kind==EnemyKind.Coral,"three edge corals");
            room.Enemies[2].Damage(40,zero);
            Expect(!room.Enemies[2].Targetable && d.Boss.Poise==0,"break coral without tentacle reward");
            d=Start(-1.35f);
            d.Preview(Move.Coral);
            Step(.9f);
            Place(back*5.75f);
            d.Preview(Move.Quake);
            Step(3.9f);
            Expect(room.Player.Life==100,"coral shields ripples");
            d=Start();
            d.Preview(Move.Coral);
            Step(1);
            var originalCoral=room.Enemies[1];
            Step(6);
            Expect(!originalCoral.Targetable,"expired coral removed");

            d=Start();
            d.Preview(Move.Dive);
            Step(.75f);
            d.Boss.Damage(100,zero);
            Expect(!d.Boss.Targetable && d.Boss.Life==d.Boss.MaxLife,"submerged protection");
            Step(1.3f);
            Expect(room.Player.Life==100,"dive landing warning");
            Step(.25f);
            Expect(d.Boss.Targetable && room.Player.Life==88,"emerge and hit");
            d=Start();
            d.Preview(Move.Dive);
            Step(1.65f);
            Place(new Vector3(4,0,-3.6f));
            Step(.7f);
            Expect(room.Player.Life==100,"dodge locked impact");

            d=Start(1.3f);
            d.Preview(Move.Bubbles);
            Step(.55f);
            Expect(room.Enemies.Count==6 && room.Enemies[1].Kind==EnemyKind.Bubble,"five bubbles");
            room.Enemies[1].Damage(1,zero);
            Expect(!room.Enemies[1].Targetable,"pop with damage");
            Step(.25f);
            Expect(room.Player.Life==97 && d.Slowed,"contact slow");
            room.Paused=true;
            Step(1.5f);
            Expect(d.Slowed,"slow pauses");
            room.Paused=false;
            Step(1.1f);
            Expect(!d.Slowed,"slow ends");
            var originalOrb=room.Enemies[5];
            Step(3.8f);
            Expect(!originalOrb.Targetable,"expired bubble removed");
            d=Start();
            d.Preview(Move.Bubbles);
            Step(.65f);
            d.Boss.Damage(5000,zero);
            room.ResolveIfDone();
            Expect(room.Finished && room.Enemies.Count==1,"cleanup hazards on win");

            Debug.Log("PASS A05 Poseidon tactics "+count);
            return count;
        }
        finally
        {
            UnityEngine.Random.state=rng;
            hall.StartPractice(0);
        }
    }
}
