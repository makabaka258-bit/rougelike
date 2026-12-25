using System;
using System.Linq;
using Apollo.Audio;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class AudioChecks
{
    [MenuItem("Apollo/Check A06 audio in Play Mode")]
    public static int Run()
    {
        var hall=Object.FindAnyObjectByType<TrainingHall>();
        if(!Application.isPlaying || !hall || hall.TuningOpen) throw new Exception("Play TrainingHall and close F4 first");
        var room=hall.Room;
        var audio=room.Sound.Manager;
        var original=audio.Bank;
        var rng=UnityEngine.Random.state;
        var bank=ScriptableObject.CreateInstance<AudioBank>();
        bank.Populate();
        var a=AudioClip.Create("Audio check A",48000,1,24000,false);
        var b=AudioClip.Create("Audio check B",48000,1,24000,false);
        var sources=audio.GetComponents<AudioSource>();
        var volumes=Enum.GetValues(typeof(AudioBus)).Cast<AudioBus>().Select(audio.Level).ToArray();
        int count=0;
        void Expect(bool ok,string title)
        {
            if(!ok) throw new Exception("FAIL A06 "+title);
            count++;
        }
        void Assign(SoundId id,AudioClip clip)
        {
            var e=bank.Get(id);
            e.clip=clip;
            e.cooldown=0;
        }
        try
        {
            Expect(original==Resources.Load<AudioBank>(AudioBank.ResourceName) && original,"default bank");
            foreach(SoundId id in Enum.GetValues(typeof(SoundId))) Expect(original.Get(id)!=null,"slot "+id);
            foreach(Cue cue in Enum.GetValues(typeof(Cue))) Expect(((SoundId)cue).ToString()==cue.ToString(),"alias "+cue);
            foreach(PoseidonDuel.Move move in Enum.GetValues(typeof(PoseidonDuel.Move)))
                Expect((SoundId.SeaWall+(int)move).ToString()=="Sea"+move,"boss mapping "+move);

            hall.StartPractice(0);
            for(int model=4;model<=15;model++)
            {
                var first=SoundId.GreatswordAttack+(model-4)*3;
                foreach(var strike in new[]{Strike.Normal,Strike.Special,Strike.Morph,Strike.Dash})
                {
                    var id=first+(strike==Strike.Special?1:strike==Strike.Morph?2:0);
                    var clip=original.Get(id).clip;
                    audio.ResetEncounter();
                    room.Sound.WeaponAction(model,strike,4);
                    Expect(clip && sources.Any(s=>s.clip==clip),"weapon route "+id);
                }
            }
            audio.UseBank(bank);
            Expect(GameAudio.GetOrCreate()==audio,"single manager");
            Expect(!audio.Play(SoundId.VoiceAttack),"empty optional clip");
            room.Sound.Play(Cue.Shot);
            Expect(sources.Any(s=>s.clip && s.clip.name=="Shot"),"synthesis fallback");
            Assign(SoundId.WalkStep,a);
            Assign(SoundId.RunStep,b);
            foreach(bool walking in new[]{false,true})
            {
                hall.StartPractice(0);
                var hero=room.Player;
                var input=new CombatInput{move=Vector3.left,walk=walking};
                int start=audio.PlayCount;
                for(int i=0;i<40;i++) hero.Tick(.025f,input);
                Expect(audio.PlayCount-start==(walking?2:3),"step cadence "+walking);
                Expect(sources.Any(s=>s.clip==(walking?a:b)),"step sound "+walking);
                for(int i=0;i<40;i++) hero.Tick(.025f,default);
                Expect(audio.PlayCount-start==(walking?2:3),"idle has no steps");
            }
            hall.StartPractice(0);
            room.Player.Tick(.025f,new CombatInput{move=Vector3.left,dodge=true});
            Expect(!sources.Any(s=>s.clip==a || s.clip==b),"dash has no steps");
            for(int i=0;i<120;i++) room.Player.Tick(.025f,new CombatInput{move=Vector3.left});
            int atWall=audio.PlayCount;
            for(int i=0;i<40;i++) room.Player.Tick(.025f,new CombatInput{move=Vector3.left});
            Expect(atWall==audio.PlayCount,"pushing into wall has no steps");
            hall.StartPractice(0);
            audio.ResetEncounter();
            Assign(SoundId.Shot,a);
            room.Sound.WeaponAction(1,Strike.Normal,1);
            Expect(sources.Count(s=>s.clip==a)==1,"general fallback");
            Assign(SoundId.BowOne,b);
            room.Sound.WeaponAction(1,Strike.Normal,1);
            Expect(sources.Count(s=>s.clip==b)==1,"stage override");

            audio.ResetEncounter();
            Assign(SoundId.Hit,a);
            var hit=bank.Get(SoundId.Hit);
            hit.variants=new[]{null,b};
            hit.volume=.5f;
            var before=UnityEngine.Random.state;
            Expect(audio.Play(SoundId.Hit) && audio.Play(SoundId.Hit),"variants play");
            Expect(UnityEngine.Random.state.Equals(before),"gameplay randomness unchanged");
            Expect(sources.Any(s=>s.clip==a) && sources.Any(s=>s.clip==b),"cycle and skip null");
            audio.SetLevel(AudioBus.Master,.8f);
            audio.SetLevel(AudioBus.Effects,.25f);
            Expect(sources.Where(s=>s.clip).All(s=>Mathf.Abs(s.volume-.1f)<.0001f),"live master x bus x event");
            audio.SetLevel(AudioBus.Effects,0);
            Expect(sources.Where(s=>s.clip).All(s=>s.volume==0),"mute active effects");
            audio.SetLevel(AudioBus.Effects,.5f);
            for(int i=0;i<70;i++) audio.Play(SoundId.Hit);
            Expect(sources.Count(s=>s.clip)<=GameAudio.EffectSlots &&
                   sources.Length==audio.GetComponents<AudioSource>().Length,"bounded pool");
            hit.cooldown=1;
            Expect(audio.Play(SoundId.Hit) && !audio.Play(SoundId.Hit),"event cooldown");

            audio.ResetEncounter();
            Assign(SoundId.MusicRuins,a);
            Assign(SoundId.MusicBoss,b);
            Assign(SoundId.SeaAmbience,a);
            Assign(SoundId.UiOpen,b);
            Expect(audio.Loop(SoundId.MusicRuins,0),"music start");
            int plays=audio.PlayCount;
            audio.Loop(SoundId.MusicRuins);
            Expect(audio.PlayCount==plays,"same music retained");
            audio.Loop(SoundId.MusicBoss);
            Expect(sources.Count(s=>s.loop && s.clip)==2,"crossfade pair");
            audio.Loop(SoundId.MusicBoss,0);
            Expect(sources.Count(s=>s.loop && s.clip)==1,"fade resolved");
            audio.Loop(SoundId.SeaAmbience,0);
            Expect(!audio.Loop(SoundId.MusicWater,0) && sources.Count(s=>s.loop && s.clip)==1,"silent room keeps ambience");
            room.Paused=true;
            Expect(audio.Paused && !audio.Play(SoundId.Hit) && audio.Play(SoundId.UiOpen),"UI through pause");
            room.Paused=false;
            Expect(!audio.Paused,"unpause");
            audio.StopAll();
            Assign(SoundId.VoiceAttack,b);
            Assign(SoundId.VoiceBossIntro,a);
            hall.StartPractice(1);
            Expect(sources.Any(s=>!s.loop && s.clip==a),"intro voice");
            Expect(!audio.Play(SoundId.VoiceAttack),"effort does not interrupt dialogue");
            Assign(SoundId.SeaWall,b);
            room.Advance(.025f);
            Expect(sources.Any(s=>!s.loop && s.clip==b),"boss wall cue");
            hall.StartPractice(2);
            Expect(!sources.Any(s=>!s.loop && s.clip==a),"restart clears voices");
            Expect(room.Sound.Manager==audio && sources.Length==audio.GetComponents<AudioSource>().Length,"reuse after restart");
            Debug.Log("PASS A06 audio "+count);
            return count;
        }
        finally
        {
            if(hall.TuningOpen) hall.ToggleTuning();
            for(int i=0;i<volumes.Length;i++) audio.SetLevel((AudioBus)i,volumes[i]);
            audio.UseBank(original);
            Object.Destroy(a);
            Object.Destroy(b);
            Object.Destroy(bank);
            hall.StartPractice(0);
            UnityEngine.Random.state=rng;
        }
    }
}
