using System;
using Apollo.Audio;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using Move=Apollo.Combat.PoseidonDuel.Move;

public static class TrainingToolsChecks
{
    [MenuItem("Apollo/Check A07 debug panel in Play Mode")]
    public static int Run()
    {
        var h=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !h || h.TuningOpen || h.Survey)
            throw new Exception("Play TrainingHall with the map and F4 closed.");
        var room=h.Room;
        var t=room.Tools;
        if(t==null || t.Open) throw new Exception("Close F5 first.");
        bool returned=h.Returned;
        var rng=UnityEngine.Random.state;
        int seed=h.Map.seed, count=0;
        void Check(bool ok,string message)
        {
            if(!ok) throw new Exception("FAIL A07 "+message);
            count++;
        }
        try
        {
            t.ResetOptions();
            h.StartPractice(0);
            h.ToggleMap();
            t.Toggle();
            t.Toggle();
            Check(h.Survey && room.Paused,"return to map");
            h.ToggleMap();
            h.ToggleTuning();
            t.Toggle();
            Check(t.Open && !h.TuningOpen && room.Paused && room.Sound.Manager.Paused,"F4 to F5");
            t.Step();
            Check(t.Hold && Mathf.Approximately(t.Seconds,1f/60) && room.Paused,"one tick");
            t.Toggle();
            Check(!t.Open && room.Paused,"keep manual pause");
            t.SetHold(false);
            Check(!room.Paused && !room.Sound.Manager.Paused,"resume");
            t.Toggle();
            Check(!t.MapSeed("999") && !t.MapSeed("bad") && h.Map.seed==seed,"invalid seed");
            Check(t.MapSeed("4567") && h.Map.seed==4567 && room.Paused,"seed + remain paused");
            Check(!t.Teleport(new Vector3(34,0,26)) && t.Teleport(Vector3.zero),"teleport");
            Check(t.AddEnemy(EnemyKind.Oracle) && t.AddEnemy(EnemyKind.Pursuer) && t.Alive==17,"spawn");
            Check(!t.AddEnemy(EnemyKind.TideKeeper),"boss isolation");
            t.ClearEnemies();
            Check(room.Enemies.Count==0 && !room.Finished && t.AddEnemy(EnemyKind.Pursuer),"replace group");
            var hero=room.Player;
            t.SetHealth(16);
            t.Immortal=true;
            hero.Hit(6);
            Check(hero.Life==16 && t.Taken==0,"god mode");
            t.Immortal=false;
            hero.Hit(6);
            Check(hero.Life==10 && t.Taken==6,"taken");
            t.SetHealth(500);
            Check(hero.Life==100,"health clamp");
            for(int i=0;i<4;i++) { t.Equip(i); Check(hero.Form.Model==i,"form "+i); }
            t.DamageScale=2;
            Check(hero.ScaleDamage(11)==22,"multiplier");
            t.Equip(0);
            t.Endless=true;
            t.Freeze=true;
            var foe=room.Enemies[0];
            var pos=foe.transform.position;
            t.Toggle();
            room.Simulate(.02f,new CombatInput{move=Vector3.right,dodge=true});
            for(int i=0;i<20;i++) room.Simulate(.02f,default);
            Check(hero.Charges==2 && foe.transform.position==pos,"dash and freeze");
            foe.Damage(999,Vector3.zero);
            Check(t.Dealt==foe.MaxLife && t.Dps>0,"overkill excluded");
            room.ResolveIfDone();
            Check(room.Finished && !t.AddEnemy(EnemyKind.Oracle),"finished");
            t.Toggle();
            h.StartPractice(2);
            Check(t.Seconds==0 && t.Dealt==0 && t.Taken==0 && room.Paused,"new room");
            t.TogglePower(Power.Plague);
            t.TogglePower(Power.Plague);
            Check(room.Current.powers[2]==Power.Plague && room.Current.powers.Length==3,"slot reorder");
            Check(room.Cast(2,Vector3.zero) && room.Cast(0,Vector3.zero) && room.FogCount==7,"reaction");
            t.RefreshSkills();
            Check(room.Cast(2,Vector3.zero),"refresh");
            Check(t.Listen(SoundId.Dodge),"preview");
            t.StopPreview();
            h.TestBoss(false);
            t.BossHealth(40);
            Check(room.Duel.Boss.Life==960 && !t.AddEnemy(EnemyKind.Oracle),"boss hp");
            foreach(Move m in Enum.GetValues(typeof(Move)))
            {
                Check(t.PreviewMove(m) && room.Duel.CurrentMove==m && room.Duel.Boss.Life==960 &&
                      !t.Freeze && room.Paused && !room.Waiting,"preview "+m);
                t.Step();
            }
            h.TestBoss(true);
            Check(!t.PreviewMove(Move.Symphony) && !t.PreviewMove(Move.Strings) && !room.Duel.Boss.HasEcho,"echo lock");
            Check(t.PreviewMove(Move.Wall) && !room.Duel.Boss.HasEcho,"returned wave");
            t.ResetOptions();
            Check(!t.Hold && !t.Endless && t.DamageScale==1 && room.Paused,"reset");
            Debug.Log("PASS A07 debug panel "+count);
            return count;
        }
        finally
        {
            t.ResetOptions();
            if(t.Open) t.Toggle();
            t.Equip(0);
            h.TestBoss(returned);
            t.MapSeed(seed.ToString());
            UnityEngine.Random.state=rng;
        }
    }
}
