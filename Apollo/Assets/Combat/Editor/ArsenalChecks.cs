using System;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Vector3;

public static class ArsenalChecks
{
    [MenuItem("Apollo/Check A13 arsenal in Play Mode")]
    public static int Run()
    {
        var hall=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall || hall.Room.Tools.Open) throw new Exception("Play TrainingHall and close F5");
        var r=hall.Room;
        var tools=r.Tools;
        int count=0;
        var previous=r.Player.Equipped;
        int mode=hall.Mode;
        bool freeze=tools.Freeze;
        float originalScale=tools.DamageScale;
        ApolloPlayer h=null;
        CombatEnemy target=null;
        void Check(bool ok,string label)
        {
            if(!ok) throw new Exception("FAIL A13 "+label);
            count++;
        }
        void Start(int model,float distance=1.65f)
        {
            r.Begin(new RoomRequest{runId="A13",roomId="test",settlementId=Guid.NewGuid().ToString(),
                spawn=zero,weapon=(Weapon)(model/2),enemies=new[]{new EnemySpawn(EnemyKind.Pursuer,0,distance)},
                bounds=new Rect(-11,-7,22,14)});
            h=r.Player;
            target=r.Enemies[0];
            tools.Equip(model);
            tools.Freeze=true;
            Physics.SyncTransforms();
        }
        void Frame(bool attack=false,bool special=false,bool down=false,bool morph=false)
        {
            h.Tick(.01f,new CombatInput{aim=forward*1.65f,attack=attack,special=special,specialDown=down,morph=morph});
        }
        void Wait(int frames){for(int i=0;i<frames;i++) Frame();}
        void SpecialStart(int hold=10)
        {
            for(int i=0;i<hold;i++) Frame(false,true,i==0);
            for(int i=0;i<80 && h.Phase!=AttackPhase.Active;i++) Frame();
        }
        try
        {
            hall.StartPractice(1);
            for(int m=4;m<16;m++)
            {
                Start(m,7);
                Check(h.Form.Model==m && h.forms[m].gameObject.activeSelf,"equip "+m);
                int seen=0;
                for(int i=0;i<550 && seen<4;i++)
                {
                    Frame(true);
                    if(h.Phase==AttackPhase.Active && h.Stage==seen+1) seen++;
                }
                Check(seen==4,"combo "+m);
                if(m==8 || m==9)
                {
                    Check(h.Flying==(m==8?2:1),"disc count");
                    for(int j=0;j<80 && h.Form.Model==m;j++) Frame(morph:true);
                    Check(h.Flying==0 && h.Form.Model==(m^1) && h.Action==Strike.Morph,"early recall "+m);
                }
                Start(m);
                Frame(true);
                for(int i=0;i<100 && h.Phase!=AttackPhase.Active;i++) Frame();
                for(int i=0;i<110 && h.LastAttack.strike!=Strike.Morph;i++) Frame(morph:true);
                Check(h.Form.Model==(m^1) && h.LastAttack.strike==Strike.Morph,"morph "+m);
                Wait(95);
                Check(h.Phase==AttackPhase.Ready,"recovery "+m);
                Start(m);
                SpecialStart();
                Check(h.LastAttack.strike==Strike.Special && h.LastAttack.model==m,"special "+m);
                if(m==6) h.Hit(20,back);
                for(int j=0;j<135 && !r.Finished;j++) { Frame(special:j<80);r.Advance(.01f); }
                Check(target.Life<target.MaxLife,"special damage "+m);
            }
            Debug.Log("PASS A13 all forms "+count);
            Start(6);SpecialStart(5);h.Hit(20,back);
            Check(h.Life==100 && h.CounterTime>0,"perfect block");
            Wait(50);h.TransformWeapon();Wait(31);Frame(true);Wait(31);
            Check(h.CounterTime==0,"axe spends counter");
            Start(6);SpecialStart(5);h.Hit(20,forward);
            Check(h.Life==80,"rear attack");
            Start(6);SpecialStart(5);h.Hit(20,back,false);
            Check(h.Life==80,"unblockable");
            Start(6);SpecialStart(35);h.Hit(20,back);
            Check(h.Life<100 && h.Life>80,"late guard");
            Start(9);
            for(int i=0;i<57;i++) Frame(false,true,i==0);
            Check(h.Spin==3,"wheel spins up");Wait(260);
            Check(h.Spin==0,"wheel winds down");
            Start(12);tools.DamageScale=.25f;
            for(int i=0;i<220 && h.Energy<5;i++) Frame(true);
            Check(h.Energy==5,"five fist stacks");
            h.TransformWeapon();
            for(int i=0;i<125 && h.Energy>0;i++) Frame(morph:h.Form.Model==12);
            Check(h.Energy==0 && h.Form.Model==13,"hammer spends");
            int before=target.Life;
            for(int i=0;i<40;i++) r.Advance(.01f);
            Check(target.Life<before,"delayed quake");
            tools.DamageScale=1;
            Start(15);SpecialStart();h.Equip(Weapon.Crescent);
            for(int i=0;i<110;i++)r.Advance(.01f);
            Check(tools.Totals(15).hits==3,"three rain hits retain owner");
            Start(14);SpecialStart();
            r.Shoot(forward*1.1f,back,0,true);
            for(int i=0;i<25;i++)r.Advance(.01f);
            Check(h.Life==100 && tools.Totals(14).hits>=2,"fan reflect");
            Start(11);SpecialStart();
            r.Shoot(forward*1.1f,back,0,true);
            for(int i=0;i<25;i++)r.Advance(.01f);
            Check(h.Life==100,"staff intercept");
            Start(5);SpecialStart();
            Check(target.Staggered,"whip bind");
            Start(4);SpecialStart(90);
            Check(target.Life==0 && target.Broken && r.Highlighting,"charged break and finish");
            Start(12);
            Frame(true);Wait(10);Frame(morph:true);
            Check(h.Action==Strike.Morph && h.Form.Model==13,"hammer folding");
            h.Hit(5,back);
            Check(h.Form.Model==12 && h.forms[12].gameObject.activeSelf,"interrupt before lock");
            Start(12);
            Frame(true);Wait(10);Frame(morph:true);Wait(28);h.Hit(5,back);
            Check(h.Form.Model==13 && h.forms[13].gameObject.activeSelf,"interrupt after lock");
            Start(12);
            Frame(true);Wait(65);
            h.TransformWeapon();
            for(int i=0;i<90;i++) h.Tick(.01f,new CombatInput{aim=back,attackDown=i==35});
            Check(h.Energy==1,"missed hammer retains stacks");
            Start(10,4.54f);SpecialStart();
            int precision=target.MaxLife-target.Life;
            Start(10,2.9f);SpecialStart();
            Check(precision>target.MaxLife-target.Life && target.Life>0,"spear tip bonus");
            Start(12);
            r.Begin(new RoomRequest{runId="multi",roomId="pair",settlementId=Guid.NewGuid().ToString(),
                spawn=zero,weapon=Weapon.Titan,bounds=new Rect(-11,-7,22,14),
                enemies=new[]{new EnemySpawn(EnemyKind.Pursuer,-.48f,1.48f),new EnemySpawn(EnemyKind.Pursuer,.48f,1.48f)}});
            h=r.Player;Physics.SyncTransforms();
            Frame(true);Wait(18);
            Check(h.Energy==1 && tools.Totals(12).hits==2,"multi contact one stack");
            Start(6);SpecialStart(5);
            for(int i=0;i<70;i++) Frame(false,true);
            h.Hit(20,back);Frame(false,true);
            Check(h.Phase==AttackPhase.Active && h.Life==93,"held guard");
            Debug.Log("PASS A13 arsenal "+count);
            return count;
        }
        finally
        {
            tools.Freeze=freeze;tools.DamageScale=originalScale;
            tools.Equip((int)previous*2);
            hall.StartPractice(mode);
        }
    }
}
