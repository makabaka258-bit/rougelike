using System;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Vector3;
using Move = Apollo.Combat.PoseidonDuel.Move;

public static class PoseidonChecks
{
    [MenuItem("Apollo/Check A04 Poseidon in Play Mode")]
    public static int Run()
    {
        var hall=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall) throw new Exception("Play TrainingHall first");
        var room=hall.Room;
        var rng=UnityEngine.Random.state;
        int count=0;
        void Expect(bool ok,string name)
        {
            if(!ok) throw new Exception("FAIL A04 "+name);
            count++;
        }
        PoseidonDuel Start(bool returned=false,Vector3? spawn=null)
        {
            var req=new RoomRequest {
                runId="verify",roomId="sea",bossId="poseidon-check",settlementId=Guid.NewGuid().ToString(),
                spawn=spawn??new Vector3(0,0,-3.6f),bounds=new Rect(-11,-7,22,14),
                enemies=new[]{new EnemySpawn(EnemyKind.TideKeeper,0,3.5f)},
                powerReturned=returned,powers=returned?new[]{Power.Harmony}:Array.Empty<Power>()
            };
            room.Begin(req);
            room.Duel.SetOpeningWave(0,4);
            return room.Duel;
        }
        void Step(float seconds)
        {
            for(int i=0;i<Mathf.RoundToInt(seconds*40);i++) room.Simulate(.025f,default);
        }
        try
        {
            hall.StartPractice(1);
            UnityEngine.Random.InitState(42);
            var d=Start();
            Step(.75f);
            Expect(room.Player.Life==100 && d.Boss.Echoes==0,"wall warning");
            Step(2.25f);
            Expect(d.Boss.Echoes==1 && room.Player.Life==83,"wall and single replay "+room.Player.Life);
            room.SetPowers(new[]{Power.Harmony});
            Expect(!room.Cast(0,zero),"equipping alone does not restore the power");
            d=Start(true);
            room.SetPowers(Array.Empty<Power>());
            Step(2.7f);
            Expect(!d.Boss.HasEcho && d.Boss.Echoes==0 && room.Player.Life==90,"return without equipping");
            d.Preview(Move.Strings);
            Expect(d.Caption!="神弦囚笼","strings gone");
            d.Preview(Move.Symphony);
            Expect(d.Caption!="诸神交响曲","symphony gone");
            d=Start(true,new Vector3(6,0,-3));
            Step(2.6f);
            Expect(room.Player.Life==100,"pillar blocks wall");
            d=Start(true);
            room.SetPowers(new[]{Power.Plague,Power.Harmony});
            Step(.25f);
            Expect(room.Cast(1,zero) && d.Cooldown>2.9f,"reflect from second slot");
            room.SetPowers(new[]{Power.Harmony});
            Expect(!room.Cast(0,zero),"no repeated reflection");
            Step(2.3f);
            Expect(room.Player.Life==100 && d.Boss.Life==d.Boss.MaxLife-110,"reflected damage");
            foreach(float yaw in new[]{0f,37f,90f,132f,180f,223f,270f,312f})
            {
                d=Start(false,zero);
                d.SetOpeningWave(yaw,4);
                Step(3.45f);
                Expect(room.Player.Life==83 && d.Boss.Echoes==1,"same heading on echo "+yaw+" life "+room.Player.Life);
                d=Start(false,Apollo.Combat.Blocks.Turn(right,yaw)*2.5f);
                d.SetOpeningWave(yaw,2.5f);
                Step(3.45f);
                Expect(room.Player.Life==100,"safe lane through both waves "+yaw);
            }
            d=Start(true,new Vector3(3,0,-1));
            d.SetOpeningWave(45,-4);
            Step(3.2f);
            Expect(room.Player.Life==100,"oblique cover behind the north-east pillar");
            d=Start(true);
            d.SetOpeningWave(-30,4);
            Step(.2f);
            Expect(room.Cast(0,zero),"reflect angled wave");
            Step(2.25f);
            Expect(room.Player.Life==100 && d.Boss.Life==d.Boss.MaxLife-110,"angled reflection hits once");
            d=Start();
            d.Preview(Move.Combo);
            Step(3.4f);
            Expect(room.Player.Life<100,"combo hits");
            d=Start();
            d.Preview(Move.Rush);
            Step(1.6f);
            Expect(d.Boss.Staggered && room.Player.Life<100,"rush and wall stun");
            d=Start(true,new Vector3(0,0,1.8f));
            d.Preview(Move.Quake);
            Step(1.1f);
            Expect(d.QuakeCharge>.88f && room.Player.Life==100,"clear harmless warning before shock");
            Step(.4f);
            Expect(d.QuakeCharge==0 && room.Player.Life==92,"first shock follows wind-up");
            Step(1.65f);
            Expect(room.Player.Life==76,"three distinct shock hits");
            d=Start(true);
            d.Preview(Move.Quake);
            Expect(room.Cast(0,zero),"return shock");
            Step(3.6f);
            Expect(d.Boss.Life==d.Boss.MaxLife-82 && room.Player.Life<100,"shock hits once");
            d=Start(true);
            d.Preview(Move.Columns);
            Step(1.7f);
            Expect(room.Cast(0,zero),"return column");
            Step(1.1f);
            Expect(d.Boss.Life==d.Boss.MaxLife-96 && room.Player.Life<100,"column damage");
            d=Start(true);
            d.Preview(Move.Vortex);
            Step(.7f);
            Expect(room.Cast(0,zero),"reverse pools");
            Step(5.2f);
            Expect(d.Boss.Life<d.Boss.MaxLife,"vortex hits charging boss");
            d=Start();
            d.Preview(Move.Beast);
            Step(.8f);
            Expect(room.Enemies.Count==3 && room.Enemies[1].Tentacle,"attackable summons");
            room.Enemies[1].Damage(50,zero);
            Expect(d.Boss.Poise>.5f,"tentacle drains poise");
            room.Enemies[2].Damage(50,zero);
            Expect(d.Boss.Broken,"second tentacle breaks poise");
            d.Boss.Damage(5000,zero);
            room.ResolveIfDone();
            Expect(room.Finished && room.Enemies.Count==1,"no summon left after clear");
            d=Start();
            d.Preview(Move.Strings);
            Step(3);
            Expect(room.Player.Life<100,"strings hit");
            d=Start(false,new Vector3(3.96f,0,0));
            d.Preview(Move.Atlantis);
            Step(4.8f);
            Expect(room.Player.Life==100 && d.Leap>0,"platform protects before slam");
            Step(.85f);
            Expect(room.Player.Life<100 && d.Leap==0,"landing hit");
            d=Start();
            d.Preview(Move.Quake);
            d.Preview(Move.Rush);
            Step(.65f);
            d.Preview(Move.Wall);
            d.Preview(Move.Symphony);
            Step(1);
            d.Boss.Damage(110,zero);
            Step(1);
            Expect(d.Caption=="交响中断" && room.Player.Life==100,"poise break cancels replay");
            d=Start();
            d.Preview(Move.Wall);
            d.Preview(Move.Quake);
            d.Preview(Move.Columns);
            Step(1.7f);
            int health=room.Player.Life;
            d.Preview(Move.Symphony);
            Step(7.4f);
            Expect(room.Player.Life<health && d.Boss.Echoes==0,"phantoms do not recursively echo");
            d=Start(true);
            d.Boss.Damage(d.Boss.MaxLife-1,zero);
            Step(.6f);
            Expect(d.Caption=="滔天巨浪" && !room.Finished,"same opening at 1 HP");
            room.Paused=true;
            Step(3);
            Expect(room.Player.Life==100 && d.Caption=="滔天巨浪","pause freezes encounter");
            room.Paused=false;
            room.Player.Hit(200);
            room.ResolveIfDone();
            Expect(room.Finished && !room.Cast(0,zero),"no response after death");
            Debug.Log("PASS A04 Poseidon "+count);
            return count;
        }
        finally
        {
            UnityEngine.Random.state=rng;
            hall.StartPractice(0);
        }
    }
}
