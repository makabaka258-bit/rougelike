using System;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;

public static class CombatChecks
{
    [MenuItem("Apollo/Check Layouts")]
    public static void Layouts()
    {
        for (int i=1000; i<=9999; i++)
            if (!TrainingMap.Reachable(i)) throw new Exception("Unreachable spawn or tile on map " + i);
        Debug.Log("PASS 9000 layouts");
    }

    [MenuItem("Apollo/Check Training Hall in Play Mode")]
    public static void Run()
    {
        var hall = UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if (!Application.isPlaying || !hall) throw new Exception("Play TrainingHall first");
        var room = hall.Room;
        int passed = 0, results = 0;
        CombatResult result = default;
        void Receive(CombatResult value) { results++; result = value; }
        void Expect(bool condition, string name)
        {
            if (!condition) throw new Exception("FAIL " + name);
            passed++;
        }
        void Step(int n)
        {
            for (int i=0;i<n;i++) room.Advance(.025f);
        }
        void Walk(Vector3 axis,int frames)
        {
            for (int i=0;i<frames;i++) room.Player.Tick(.025f,axis,axis,i==0,false,false,false);
        }
        var ahead=Vector3.forward;
        var idle=Vector3.zero;
        room.Resolved+=Receive;
        try
        {
            hall.StartPractice(0);
            Expect(hall.Map.Connected==hall.Map.Walkable && room.Enemies.Count==15,"spawn count");
            Expect(Vector3.Distance(room.Player.transform.position,room.Current.spawn)<.01f,"entry");
            Walk(Vector3.left,120);
            float x=room.Player.transform.position.x;
            Expect(x > -11 && x < -10,"dash against cliff " + x);
            hall.StartPractice(0);
            room.Player.transform.position = new Vector3(4,0,2);
            Physics.SyncTransforms();
            Walk(Vector3.right,18);
            Expect(room.Player.transform.position.x < 5,"dash blocked by cover");
            hall.StartPractice(0);
            var h=room.Player;
            h.Tick(.025f,Vector3.right,ahead,true,false,false,false);
            h.Hit(50);
            Expect(h.Life==100 && h.transform.position.x>0,"dodge immunity");
            var request=new RoomRequest { runId="r",roomId="c",settlementId="s",spawn=Vector3.zero,
                bounds=new Rect(-11,-7,22,14),enemies=new[]{new EnemySpawn(EnemyKind.Pursuer,0,2)} };
            room.Begin(request);
            h=room.Player;
            h.Tick(.025f,idle,ahead,false,false,true,false);
            Expect(room.Enemies[0].Marked && room.Enemies[0].Life==40,"sweep");
            Expect(h.TransformWeapon() && h.Transformed && !h.TransformWeapon(),"bow and transform lock");
            for(int i=0;i<20;i++) h.Tick(.025f,idle,ahead,false,false,true,false);
            h.Tick(.025f,idle,ahead,false,false,false,true);
            Step(10);
            room.ResolveIfDone();
            Expect(result.cleared && !result.died && result.settlementId=="s" && results==1,"mark burst and exactly one result");

            request.settlementId="death";
            request.weapon=Weapon.Lyre;
            request.enemies[0]=new EnemySpawn(EnemyKind.Pursuer,0,1.6f);
            room.Begin(request);
            h=room.Player;
            h.Tick(.025f,idle,ahead,false,false,true,false);
            Expect(h.Notes==1 && h.TransformWeapon(),"twin blades");
            for(int i=0;i<10;i++) h.Tick(.025f,idle,ahead,false,false,true,false);
            Expect(h.Notes==0 && room.Enemies[0].Life==27,"lyre burst");
            h.Hit(150);
            room.ResolveIfDone();
            room.ResolveIfDone();
            Expect(results==2 && result.died && !result.cleared,"single death event");

            hall.StartPractice(1);
            request=room.Current;
            request.powerReturned=false;
            room.Begin(request);
            Step(100);
            Expect(room.Enemies[0].Echoes==1,"borrowed echo");
            request.powerReturned=true;
            room.Begin(request);
            Step(100);
            Expect(!room.Enemies[0].HasEcho && room.Enemies[0].Echoes==0 && room.Player.Life<100,"base attack without echo");
            hall.StartPractice(2);
            var point=Vector3.left*4;
            Expect(room.Cast(0,point) && room.Cast(1,point) && room.FogCount==7,"connected fog");
            Expect(room.Cast(2,point) && room.FogCount==6,"cleanse");
            hall.StartPractice(2);
            room.ToggleChannel();
            Expect(room.Cast(0,point) && room.Cast(1,point) && room.FogCount==3,"disconnected fog");
            bool rejected=false;
            try { room.SetPowers(new[]{ Power.Plague,Power.Purify,Power.Harmony,Power.Plague }); }
            catch(ArgumentException) { rejected=true; }
            Expect(rejected,"fourth slot rejected");
            hall.StartPractice(0);
            request=room.Current;
            request.spawn=new Vector3(8,0,2);
            request.enemies=new[]{new EnemySpawn(EnemyKind.Pursuer,4,2)};
            room.Begin(request);
            Step(240);
            Expect(room.Player.Life<100,"detour around cover " + room.Enemies[0].transform.position);
            Debug.Log("PASS " + passed + " combat checks");
        }
        finally
        {
            room.Resolved-=Receive;
            hall.StartPractice(0);
        }
    }
}
