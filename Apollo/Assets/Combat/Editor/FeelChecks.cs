using System;
using Apollo.Combat;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Vector3;

public static class FeelChecks
{
    [MenuItem("Apollo/Check A03 feel in Play Mode")]
    public static int Run()
    {
        var hall=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall) throw new Exception("Play TrainingHall first");
        int count=0;
        void Expect(bool ok,string note)
        {
            if(!ok) throw new Exception("FAIL A03 "+note);
            count++;
        }
        hall.StartPractice(1);
        var room=hall.Room;
        var settings=room.Tuning;
        ApolloPlayer h=null;
        void Start(params Vector3[] enemies)
        {
            room.Begin(new RoomRequest {runId="feel",roomId="check",settlementId=Guid.NewGuid().ToString(),
                spawn=zero,bounds=new Rect(-11,-7,22,14),
                enemies=Array.ConvertAll(enemies,p=>new EnemySpawn(EnemyKind.Pursuer,p.x,p.z))});
            h=room.Player;
        }
        void Tick(int frames, CombatInput input=default)
        {
            for(int i=0;i<frames;i++) h.Tick(.01f,input);
        }
        CombatInput press=new(){aim=forward,attack=true};
        CombatInput dodge=new(){aim=forward,move=forward,dodge=true};
        try
        {
            foreach(int fps in new[]{30,60,144})
            {
                Start(forward*2);
                for(int i=0;i<fps*.6f;i++) h.Tick(1f/fps,i==0?press:default);
                Expect(room.Enemies[0].Life==40,"one hit at "+fps);
            }
            Start(forward*6);
            Tick(40,press);
            Tick(17);
            Expect(h.Phase==AttackPhase.Ready && h.Stage==1,"release does not auto-chain");
            Start(forward*6);
            Tick(1,press);
            Tick(35);
            Tick(1,press);
            Tick(10);
            Expect(h.Stage==2,"early tap queued");
            Start(forward*5);
            Tick(1,press);
            Tick(1,dodge);
            Expect(h.Dashing && h.Charges==1,"cancel early startup");
            Start(forward*2);
            Tick(1,press);
            for(int i=0;i<30 && room.HitStop<=0;i++) Tick(1);
            Tick(1,new CombatInput{aim=right,dodge=true,morph=true,attack=true});
            Expect(h.Dashing && !h.Transformed && room.HitStop==0,"dodge wins on contact");
            Start(forward*1.6f);
            Tick(1,dodge); Tick(15);
            Expect(h.transform.position.z>3 && h.Invulnerable,"pass through opponent");
            Expect(!Physics.GetIgnoreCollision(h.GetComponent<Collider>(),room.Enemies[0].GetComponent<Collider>()),"collision restored");
            Tick(1,dodge); Tick(15);
            Tick(1,dodge);
            Expect(!h.Dashing && h.Charges==0,"two charges only before refill");
            Tick(100);
            Expect(h.Charges==2,"serial recharge");
            foreach(var weapon in new[]{Weapon.Lyre,Weapon.Crescent})
            foreach(bool alt in new[]{false,true})
            {
                Start(forward*6);
                h.Equip(weapon);
                if(alt) h.TransformWeapon();
                Tick(1,dodge); Tick(8); Tick(1,press); Tick(7);
                Expect(h.Action==Strike.Dash && h.Phase!=AttackPhase.Ready,"dash strike "+h.Form.Name);
            }
            Start(new Vector3(.4f,0,3.35f));
            Tick(1,press);
            Expect(h.Aim.x>0,"front assist");
            Tick(33);
            Expect(room.Enemies[0].Life<64,"assist step");
            Start(back);
            Tick(1,press);
            Expect(h.Aim==forward,"no snap behind");
            Start(new Vector3(1.5f,0,1.8f),new Vector3(-1.5f,0,1.8f));
            Tick(1,press); Tick(15);
            Expect(room.Enemies[1].Life<64 && room.Enemies[0].Life==64,"swept arc first side");
            Tick(23);
            Expect(room.Enemies[0].Life==40 && room.Enemies[1].Life==40,"swept arc other side");
            Start(forward*2,right*4);
            Tick(1,press);
            for(int i=0;i<35 && room.HitStop==0;i++) Tick(1);
            var other=room.Enemies[1];
            var before=other.transform.position;
            room.Simulate(.01f,new CombatInput{move=right});
            Expect(room.HitStop>0 && other.transform.position!=before,"other actors keep moving");
            Expect(h.Movement.x>0,"movement during local stop");
            Start(right*2);
            room.Enemies[0].Damage(24,right*.1f);
            room.Enemies[0].Tick(.21f);
            room.Enemies[0].Damage(18,right*.1f);
            Expect(room.Enemies[0].Broken,"poise break");
            Start(forward*1.2f,right*1.2f,left*1.2f);
            int peak=0;
            for(int i=0;i<115;i++)
            {
                room.Advance(.01f);
                int concurrent=0;
                foreach(var e in room.Enemies) if(e.WindingUp) concurrent++;
                peak=Mathf.Max(peak,concurrent);
            }
            Expect(peak==2,"stagger enemy pressure");
            Start(forward*3);
            Tick(6,new CombatInput{move=right});
            Tick(1,new CombatInput{move=left});
            Expect(h.Movement.x<-.9f,"reverse");
            room.Tuning=new CombatTuning{impact=0,shake=0};
            room.Impact(right,30);
            Expect(room.CameraKick==zero && room.HitStop==0,"disable feedback");
            hall.ToggleTuning();
            Expect(room.Paused && hall.TuningOpen,"panel pauses");
            hall.ToggleTuning();
            Expect(!room.Paused,"panel resumes");
            Expect(room.Sound.PlayCount>0,"audio events");
            Debug.Log("PASS "+count+" feel checks");
            return count;
        }
        finally
        {
            room.Tuning=settings;
            if(hall.TuningOpen) hall.ToggleTuning();
            hall.StartPractice(0);
        }
    }
}
