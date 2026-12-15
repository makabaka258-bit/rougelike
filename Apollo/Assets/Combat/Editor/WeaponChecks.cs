using System;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Vector3;

public static class WeaponChecks
{
    [MenuItem("Apollo/Check weapon actions in Play Mode")]
    public static int Run()
    {
        var hall=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall) throw new Exception("Play TrainingHall first");
        int tests=0;
        void Check(bool pass,string message)
        {
            if(!pass) throw new Exception("FAIL "+message);
            tests++;
        }
        hall.StartPractice(1);
        var room=hall.Room;
        ApolloPlayer h=null;
        void Start(Weapon weapon,bool alt,params Vector3[] enemies)
        {
            var list=Array.ConvertAll(enemies,p=>new EnemySpawn(EnemyKind.Pursuer,p.x,p.z));
            room.Begin(new RoomRequest {runId="actions",roomId="hall",settlementId=Guid.NewGuid().ToString(),
                spawn=zero,weapon=weapon,enemies=list,bounds=new Rect(-11,-7,22,14)});
            h=room.Player;
            if(alt) h.TransformWeapon();
            for(int i=0;i<32;i++) h.Tick(.01f,new CombatInput{aim=forward*4});
        }
        void Frames(int count, bool attack=false, bool special=false,bool simulate=false)
        {
            for(int i=0;i<count;i++)
            {
                h.Tick(.01f,new CombatInput{aim=forward*5,attack=attack,special=special,specialDown=special&&i==0});
                if(simulate) room.Advance(.01f);
            }
        }
        void Release() => h.Tick(.01f,new CombatInput{aim=forward,specialUp=true});
        try
        {
            foreach(Weapon weapon in new[]{Weapon.Crescent,Weapon.Lyre})
            foreach(bool alt in new[]{false,true})
            {
                Start(weapon,alt,forward*5);
                string form=h.Form.Name;
                int seen=0;
                for(int i=0;i<450 && seen<4;i++)
                {
                    Frames(1,true);
                    if(h.Stage==seen+1 && h.Phase==AttackPhase.Active) seen++;
                }
                Check(seen==4,form+" four strikes");
                Frames(145);
                Check(h.Stage==0,form+" reset");
                Frames(1,true);
                Check(h.Phase==AttackPhase.Windup,form+" windup");
                for(int i=0;i<90 && h.Phase!=AttackPhase.Recovery;i++) Frames(1);
                Check(h.TransformWeapon() && h.Action==Strike.Morph && h.Transformed!=alt,form+" morph");
                Frames(70);
                Frames(1,true);
                for(int i=0;i<90 && h.Phase!=AttackPhase.Recovery;i++) Frames(1);
                h.Tick(.01f,new CombatInput{dodge=true,aim=right});
                Check(h.Phase==AttackPhase.Ready && h.Invulnerable,form+" cancel recovery");
            }
            Start(Weapon.Crescent,false,new Vector3(-1,0,4),new Vector3(1,0,4),forward*5.9f,back*2);
            Frames(35,false,true);
            Check(room.Enemies[0].Life==64 && room.Enemies[1].Life==64,"hook waits for contact");
            for(int i=0;i<30 && room.HitStop<=0;i++) Frames(1);
            Check(room.HitStop>0 && room.Enemies[1].Staggered,"stagger and hit-stop");
            Frames(32); // freeze enemy positions until the entire blade has passed
            for(int i=0;i<25;i++) room.Advance(.01f);
            Check(room.Enemies[0].Life==32 && room.Enemies[1].Life==32,"hook two");
            Check(room.Enemies[0].transform.position.z<2 && room.Enemies[1].transform.position.z<2,"pull");
            Check(room.Enemies[2].Life==64 && room.Enemies[3].Life==64,"hook limit");
            Start(Weapon.Crescent,true,forward*2,forward*4,forward*6);
            Frames(2,false,true);
            Release();
            Frames(39,false,false,true);
            int life=room.Enemies[0].Life;
            Check(life>0 && life<30 && room.Enemies[1].Life==life && room.Enemies[2].Life==life,"pierce once");
            Start(Weapon.Crescent,true,forward*4);
            Frames(170,false,true);
            Check(h.Charge==1 && room.Enemies[0].Life==64,"charge before release");
            Release();
            Frames(40,false,false,true);
            Check(room.Enemies[0].Life==0,"full charge");
            Start(Weapon.Lyre,false,forward*1.4f,forward*3.5f,forward*5.5f);
            Frames(40,false,true);
            Check(h.transform.position.z>5.8f && h.Notes==3,"rush through actors");
            foreach(var e in room.Enemies) Check(e.Life==26,"rush once");
            Start(Weapon.Lyre,false,forward*6);
            h.transform.position=new Vector3(6,0,-1);
            Physics.SyncTransforms();
            Frames(40,false,true);
            Check(h.transform.position.z<1.2f,"rush respects cover");

            Start(Weapon.Lyre,true,forward*2,forward*4,right*3);
            h.Tick(.01f,new CombatInput{aim=right*3});
            Check(h.Target==room.Enemies[2],"point selection");
            h.Tick(.01f,new CombatInput{aim=right*3,cycle=1});
            Check(h.Target==room.Enemies[0],"cycle");
            h.Tick(.01f,new CombatInput{aim=forward*4,attack=true});
            Frames(16);
            Check(h.Target==room.Enemies[1],"aim change");
            room.Enemies[1].transform.position=new Vector3(.9f,0,4);
            Frames(35,false,false,true);
            Check(room.Enemies[0].Life==64 && room.Enemies[1].Life==48,"track past nearer target");
            room.Enemies[1].Damage(99,zero);
            Frames(1);
            Check(h.Target!=room.Enemies[1],"drop defeated target");
            Start(Weapon.Lyre,true,new Vector3(9,0,3),forward*13);
            Check(!h.Target,"cover and range filter");
            Frames(24,false,true);
            Check(h.Buff!=Blessing.None && h.BuffTime==15 && h.BuffCooldown==20,"buff clock");
            h.TickBuff(2);
            h.Equip(Weapon.Crescent);
            h.Equip(Weapon.Lyre);
            h.Inspire();
            Check(h.BuffCooldown==18 && h.BuffTime==13,"swap does not bypass cooldown");
            h.TickBuff(13);
            Check(h.Buff==Blessing.None && h.BuffCooldown==5,"expiry");
            h.TickBuff(5);
            h.Inspire();
            Check(h.BuffCooldown==20,"recast at 20");
            Start(Weapon.Crescent,false,forward*2);
            h.Hit(20,right);
            Frames(10,true);
            Check(h.transform.position.x>.2f && h.Phase==AttackPhase.Ready,"player stagger");
            Start(Weapon.Crescent,false,forward*1.5f);
            for(int i=0;i<62;i++) room.Advance(.01f);
            Check(room.Enemies[0].WindingUp && room.Enemies[0].Warning>0,"telegraph");
            room.Enemies[0].Damage(30,zero);
            Check(!room.Enemies[0].WindingUp && room.Enemies[0].Staggered,"interrupt telegraph");
            Start(Weapon.Crescent,false,forward*2);
            room.Simulate(.02f,new CombatInput{attack=true,aim=forward});
            for(int i=0;i<32 && room.HitStop<=0;i++) room.Simulate(.01f,new CombatInput{aim=forward});
            Check(room.HitStop>0 && h.Phase==AttackPhase.Active && room.CameraKick.sqrMagnitude>0,"hit stop and camera shake");
            room.Simulate(.01f,new CombatInput{aim=forward,morph=true});
            for(int i=0;i<11;i++) room.Simulate(.02f,new CombatInput{aim=forward});
            Check(h.Transformed && h.Action==Strike.Morph,"buffered transform");
            Start(Weapon.Crescent,true,new Vector3(6,0,5));
            h.transform.position=new Vector3(6,0,-2);
            Physics.SyncTransforms();
            Frames(30,false,true);
            Release();
            Frames(42,false,false,true);
            Check(room.Enemies[0].Life==64,"piercer blocked by cover");
            var randomState=UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(42);
                int mask=0;
                for(int i=0;i<50 && mask!=7;i++)
                {
                    Start(Weapon.Lyre,true,forward*4);
                    h.Inspire();
                    mask |= 1 << ((int)h.Buff-1);
                    if(h.Buff==Blessing.Guard) { h.Hit(50); if(h.Life!=55) throw new Exception("guard"); }
                    if(h.Buff==Blessing.Might && h.ScaleDamage(100)!=115) throw new Exception("might");
                    if(h.Buff==Blessing.Tempo && h.AttackSpeed!=1.2f) throw new Exception("tempo");
                }
                Check(mask==7,"all buff values");
            }
            finally { UnityEngine.Random.state=randomState; }
            Debug.Log("PASS "+tests+" weapon checks");
            return tests;
        }
        finally { hall.StartPractice(0); }
    }
}
