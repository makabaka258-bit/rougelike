using System;
using System.Collections.Generic;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Vector3;

public static class CombatEventChecks
{
    [MenuItem("Apollo/Check A09 combat events in Play Mode")]
    public static int Run()
    {
        var hall=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall || hall.Room.Tools.Open || hall.TuningOpen || hall.Survey)
            throw new Exception("Play TrainingHall with F4, F5 and map closed.");
        var room=hall.Room;
        var tools=room.Tools;
        int checks=0, results=0;
        var rng=UnityEngine.Random.state;
        bool returned=hall.Returned, equipped=hall.HarmonyEquipped;
        var events=new List<CombatEvent>();
        void OnResult(CombatResult result) => results++;
        void Check(bool ok,string message)
        {
            if(!ok) throw new Exception("FAIL A09 "+message);
            checks++;
        }
        void Step(int frames)
        {
            for(int i=0;i<frames;i++) room.Simulate(.01f,new CombatInput{aim=forward*2});
        }
        room.Observed+=events.Add;
        room.Resolved+=OnResult;
        try
        {
            tools.ResetOptions();
            for(int model=0;model<16;model++)
            {
                tools.PracticeLink(model);
                events.Clear();
                Check(room.Enemies.Count==1 && tools.Dealt==0 && !tools.Passed,"fresh drill");
                var id=room.Current.settlementId;
                room.Simulate(.01f,new CombatInput{aim=forward*2,attackDown=true,attack=true});
                for(int tick=0;tick<90 && tools.Dealt==0;tick++) Step(1);
                Check(tools.Dealt>0,"normal hits "+model);
                room.Simulate(.01f,new CombatInput{aim=forward*2,morph=true});
                Step(105);
                var f=tools.Totals(model^1);
                Check(f.morphs==1 && f.links==1 && tools.Passed,"normal then morph "+model);
                Check(f.morphDamage>0 && tools.Dealt==tools.Totals(model).damage+f.morphDamage,"credit "+model);
                Check(events.TrueForAll(e=>e.settlementId==id) &&
                    events.FindAll(e=>e.kind==CombatEventKind.Transform).Count==1,"event ids");
                tools.Pin();
                tools.Retry();
                Check(tools.Baseline!=null && tools.Links==0 && tools.Drill==model,"retry");
            }
            tools.PracticeLink(1);
            room.Simulate(.01f,new CombatInput{aim=forward*2,attackDown=true});
            for(int i=0;i<80 && room.Player.LastAttack.id==0;i++) Step(1);
            Check(tools.Dealt==0 && room.Player.LastAttack.model==1,"arrow in flight");
            tools.Equip(0);
            Step(35);
            Check(tools.Totals(1).damage>0 && tools.Totals(0).damage==0,"arrow keeps bow owner");
            tools.PracticeLink(0);
            events.Clear();
            room.Simulate(.01f,new CombatInput{dodge=true,aim=back});
            room.Player.Hit(20);
            Check(tools.Dodges==1 && tools.Taken==0,"dodge");
            Step(70);
            room.Player.Hit(10);
            room.Player.Hit(10);
            Check(tools.Taken==10,"grace period");
            int prior=results;
            var foe=room.Enemies[0];
            foe.Damage(5000,zero);
            foe.Damage(5000,zero);
            room.ResolveIfDone();
            room.ResolveIfDone();
            Check(tools.Dealt==foe.MaxLife && tools.Kills==1 && results==prior+1,"overkill and settle once");
            Check(events.FindAll(e=>e.kind==CombatEventKind.Kill).Count==1,"single kill");
            hall.StartPractice(2);
            room.Enemies[0].transform.position=zero;
            Check(room.Cast(0,zero) && !room.Cast(0,zero) && tools.Casts==1,"successful power only");
            room.Advance(.02f);
            Check(tools.WaterDamage>0 && tools.WaterDamage==tools.Dealt,"water attribution");
            foreach(int state in new[]{0,1,2})
            {
                tools.CompareBoss(state!=0,state==2);
                room.Waiting=false;
                Step(25);
                Check(room.Duel.Boss.HasEcho==(state==0),"boss inheritance "+state);
                Check(room.Cast(0,zero)==(state==2) && !room.Cast(0,zero),"reply gate "+state);
                Step(275);
                Check(tools.Counters==(state==2?1:0) && (tools.CounterDamage>0)==(state==2),"counter "+state);
                Check(room.Duel.Boss.Echoes==(state==0?1:0),"echo "+state);
            }
            hall.TestBoss(false);
            room.Duel.Boss.Damage(5000,zero);
            room.ResolveIfDone();
            Check(hall.Returned && hall.HarmonyEquipped,"training first win");
            hall.StartPractice(2);
            room.Player.Hit(5000);
            room.ResolveIfDone();
            int before=events.Count;
            var survivor=room.Enemies[0];
            survivor.Damage(5000,zero);
            Check(room.Finished && survivor.Life==survivor.MaxLife && events.Count==before,"closed after death");
            hall.StartPractice(1);
            room.SetPowers(Array.Empty<Power>());
            Check(hall.Returned && !room.Duel.Boss.HasEcho && !room.Cast(0,zero),"death keeps return without slot");
            Debug.Log("PASS A09 combat events "+checks);
            return checks;
        }
        finally
        {
            room.Observed-=events.Add;
            room.Resolved-=OnResult;
            hall.TestBoss(returned,equipped);
            hall.StartPractice(0);
            UnityEngine.Random.state=rng;
        }
    }
}
