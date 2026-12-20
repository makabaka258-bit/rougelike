using System;
using System.IO;
using System.Linq;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;

// Exercises override data in memory only. No project CSV is written by these tests.
public static class BalanceChecks
{
    [MenuItem("Apollo/Check A08 balance tables")]
    public static int Tables()
    {
        int count=0;
        var files=Balance.Files().ToDictionary(file=>file,Balance.Bundled);
        Balance.Read(file=>files[file],(file,cols,range,integer)=>count++);
        void Reject(string label,string file,Func<string,string> change)
        {
            try { Balance.Read(id=>id==file?change(files[id]):files[id]); }
            catch(InvalidDataException) { return; }
            throw new Exception("Accepted invalid table "+label);
        }
        Reject("duplicate","Hero",text=>text+"\n"+text.Split('\n')[1]);
        Reject("missing","Hero",text=>string.Join("\n",text.Split('\n').Where(row=>!row.StartsWith("Hero.charges,"))));
        Reject("unknown","Hero",text=>text.Replace("Hero.charges,","Hero.unknown,"));
        Reject("decimal count","Hero",text=>Replace(text,"Hero.charges","2.5"));
        Reject("infinite","Hero",text=>Replace(text,"Hero.dashTime","Infinity"));
        Reject("zero duration","SunBow",text=>Replace(text,"SunBowSpecial.active","0"));
        Reject("bands","Tactics",text=>Replace(text,"Phase1.above","1"));
        Reject("min max","Normals",text=>Replace(Replace(text,"Dive.min","5"),"Dive.max","2"));
        Reject("bridge","World",text=>Replace(Replace(text,"Map.bridgeMin","3"),"Map.bridgeMax","2"));
        Reject("row format","World",text=>text+"\nbad");
        Debug.Log($"PASS A08  {files.Count} sheets  {count} values  10 rejected inputs");
        return count;
    }

    static string Replace(string text,string key,string value)
    {
        string[] lines=text.Split('\n');
        int n=Array.FindIndex(lines,row=>row.StartsWith(key+",",StringComparison.Ordinal));
        if(n<0) throw new Exception("Missing key "+key);
        var cols=lines[n].Split(',');
        cols[1]=value;
        lines[n]=string.Join(",",cols);
        return string.Join("\n",lines);
    }

    [MenuItem("Apollo/Check A08 reload in Play Mode")]
    public static int Run()
    {
        var hall=UnityEngine.Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall || hall.Survey || hall.TuningOpen)
            throw new Exception("Play TrainingHall with F4 and the map closed.");
        var room=hall.Room;
        var tools=room.Tools;
        int checks=0;
        void Check(bool ok,string label)
        {
            if(!ok) throw new Exception("FAIL A08 "+label);
            checks++;
        }
        string Changed(string file)
        {
            var data=Balance.Bundled(file);
            return file switch {
                "Hero"=>Replace(Replace(Replace(data,"Hero.maxHealth","157"),"Hero.charges","4"),"Feel.dashLength","4.6"),
                "Scythe"=>Replace(Replace(data,"Scythe.reach","3.7"),"ScytheFirst.windup","0.52"),
                "SunBow"=>Replace(data,"SunBow.chargeTime","2.4"),
                "Lyre"=>Replace(Replace(data,"Lyre.range","17"),"Lyre.cooldown","31"),
                "World"=>Replace(Replace(data,"Water.damage","3"),"Map.cornerGuard","0"),
                "Enemies"=>Replace(data,"Pursuer.hp","123"),
                "Tactics"=>Replace(data,"Boss.hp","3270"),
                "Strong"=>Replace(data,"Quake.cooldown","19"),
                "Normals"=>Replace(data,"Dive.damage","24"),
                "Harmony"=>Replace(data,"Strings.cooldown","14"),
                "TwinBlades"=>Replace(data,"TwinBladesSpecial.active","0.42"),
                _=>data
            };
        }
        bool wasOpen=tools.Open;
        int mode=hall.Mode;
        var rng=UnityEngine.Random.state;
        try
        {
            hall.StartPractice(0);
            var active=room.Player;
            var old=Balance.GameData;
            Check(!Balance.TryReload(out string issue,file=>file=="Hero"?Replace(Changed(file),"Hero.charges","0"):Changed(file))
                && issue.Contains("Hero.charges"),"error location");
            Check(old==Balance.GameData && active==room.Player,"atomic failure");
            Check(tools.ReloadBalance(Changed) && tools.Open && room.Paused,"reload");
            Check(room.Player!=active && room.Player.Life==157 && room.Player.Charges==4,"player");
            Check(room.Tuning.dashLength==4.6f && room.Enemies.Count==11,"feel and map");
            Check(room.Enemies.First(e=>e.Kind==EnemyKind.Pursuer).Life==123 &&
                room.Enemies.First(e=>e.Kind==EnemyKind.Oracle).Life==Balance.GameData.Oracle.hp,"enemy");
            Check(Scythe.Reach==3.7f && new Scythe().MotionFor(Strike.Normal,1).windup==.52f,"scythe");
            Check(new TwinBlades().MotionFor(Strike.Special,0).active==.42f,"rush");
            Check(Balance.GameData.SunBow.chargeTime==2.4f,"charge");
            room.Player.Inspire();
            Check(TargetSelector.Range==17 && room.Player.BuffCooldown==31,"lyre");
            hall.StartPractice(1);
            Check(room.Duel.Boss.Life==3270,"boss");
            room.Duel.Preview(PoseidonDuel.Move.Quake);
            Check(room.Duel.Remaining(PoseidonDuel.Move.Quake)==19 && Balance.GameData.Dive.damage==24
                && Balance.GameData.Strings.cooldown==14,"move tables");
            hall.StartPractice(2);
            var enemy=room.Enemies[0];
            enemy.transform.position=Vector3.zero;
            int hp=enemy.Life;
            Check(room.Cast(0,Vector3.zero),"fog cast");
            room.Advance(.02f);
            Check(enemy.Life==hp-3,"fog damage");
            Debug.Log("PASS A08 live overrides "+checks);
            return checks;
        }
        finally
        {
            if(!tools.ReloadBalance(Balance.Bundled)) throw new Exception("Could not restore bundled tables");
            hall.StartPractice(mode);
            if(!wasOpen && tools.Open) tools.Toggle();
            UnityEngine.Random.state=rng;
        }
    }
}
