using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apollo.Audio
{
    // One service per loaded game scene. Consumers keep a reference rather than searching per sound.
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        [SerializeField] AudioBank bank;
        public AudioBank Bank=>bank;
        public bool Paused { get; private set; }
        public int PlayCount { get; private set; }
        public const int EffectSlots=12;
        const string Pref="Apollo.Audio.";
        static readonly float[] defaults={1,.55f,.65f,.5f,.9f,.8f};
        readonly float[] levels=new float[defaults.Length];
        readonly System.Random random=new();
        readonly Dictionary<SoundId,AudioClip> last=new();
        readonly Dictionary<SoundId,double> next=new();
        readonly List<Track> tracks=new();
        readonly List<Track> effects=new(),ui=new();
        Track voice;
        bool changed;

        sealed class Track
        {
            public AudioSource source;
            public AudioBus bus;
            public SoundId id;
            public float gain,fade,target,speed;
            public double start;
            public bool suspended;
            public void Stop()
            {
                source.Stop();
                source.clip=null;
                suspended=false;
                fade=target=0;
            }
        }

        public static GameAudio GetOrCreate()
        {
            var audio=FindAnyObjectByType<GameAudio>();
            return audio ? audio : new GameObject("Apollo Audio").AddComponent<GameAudio>();
        }

        void Awake()
        {
            if(!bank) bank=Resources.Load<AudioBank>(AudioBank.ResourceName);
            for(int i=0;i<levels.Length;i++)
                levels[i]=Mathf.Clamp01(PlayerPrefs.GetFloat(Pref+(AudioBus)i,defaults[i]));
            for(int i=0;i<EffectSlots;i++) effects.Add(Add(AudioBus.Effects));
            for(int i=0;i<3;i++) ui.Add(Add(AudioBus.UI));
            voice=Add(AudioBus.Voice);
            for(int i=0;i<2;i++) { Add(AudioBus.Music); Add(AudioBus.Ambience); }
        }

        Track Add(AudioBus bus)
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.loop=bus is AudioBus.Music or AudioBus.Ambience;
            source.priority=bus==AudioBus.Voice?32:source.loop?64:128;
            var track=new Track { source=source,bus=bus };
            tracks.Add(track);
            return track;
        }

        public void UseBank(AudioBank value)
        {
            StopAll();
            bank=value;
            last.Clear();
        }
        public bool Has(SoundId id)=>bank && bank.Get(id)?.Assigned==true;
        public float Level(AudioBus bus)=>levels[(int)bus];
        public void SetLevel(AudioBus bus,float value)
        {
            value=Mathf.Clamp01(value);
            if(Mathf.Approximately(Level(bus),value)) return;
            levels[(int)bus]=value;
            changed=true;
            foreach(var t in tracks) Apply(t);
        }
        public void ResetLevels()
        {
            for(int i=0;i<levels.Length;i++) SetLevel((AudioBus)i,defaults[i]);
        }
        public void SaveLevels()
        {
            if(!changed) return;
            for(int i=0;i<levels.Length;i++) PlayerPrefs.SetFloat(Pref+(AudioBus)i,levels[i]);
            PlayerPrefs.Save();
            changed=false;
        }
        void Apply(Track t)=>t.source.volume=Level(AudioBus.Master)*Level(t.bus)*t.gain*t.fade;
        public void PauseWorld(bool value)
        {
            if(Paused==value) return;
            Paused=value;
            foreach(var t in tracks)
            {
                if(t.bus==AudioBus.UI) continue;
                if(value && t.source.isPlaying) { t.suspended=true; t.source.Pause(); }
                else if(!value && t.suspended) { t.source.UnPause(); t.suspended=false; }
            }
        }

        static Track Free(List<Track> pool)
        {
            Track oldest=pool[0];
            foreach(var t in pool)
            {
                if(!t.source.isPlaying) return t;
                if(t.start<oldest.start) oldest=t;
            }
            return oldest;
        }

        void Begin(Track t,SoundId id,AudioClip clip,float gain,float pitch,float fade)
        {
            t.Stop();
            t.id=id;
            t.gain=gain;
            t.fade=fade;
            t.target=1;
            t.start=AudioSettings.dspTime;
            t.source.clip=clip;
            t.source.pitch=pitch;
            Apply(t);
            t.source.Play();
            last[id]=clip;
            PlayCount++;
        }

        public bool Play(SoundId id,float gain=1)
        {
            var bus=AudioBank.Bus(id);
            if(bus is AudioBus.Music or AudioBus.Ambience) return Loop(id);
            if(!Has(id)) return false;
            var entry=bank.Get(id);
            last.TryGetValue(id,out var prev);
            return OneShot(id,entry.Choose(random,prev),entry.volume*gain,entry.cooldown,entry.pitchVariation);
        }

        // Legacy procedural sounds enter the same pool and obey the same volume and pause rules.
        internal bool OneShot(SoundId id,AudioClip clip,float gain,float cooldown,float pitchVariation=0)
        {
            var bus=AudioBank.Bus(id);
            if(!clip || (Paused && bus!=AudioBus.UI) || gain<=0) return false;
            double now=AudioSettings.dspTime;
            if(next.TryGetValue(id,out var allowed) && now<allowed) return false;
            var track=bus==AudioBus.Voice?voice:Free(bus==AudioBus.UI?ui:effects);
            if(bus==AudioBus.Voice && track.source.isPlaying && id is SoundId.VoiceAttack or SoundId.VoiceHurt)
                return false;
            next[id]=now+Mathf.Max(0,cooldown);
            float pitch=1+pitchVariation*((float)random.NextDouble()*2-1);
            Begin(track,id,clip,Mathf.Clamp01(gain),pitch,1);
            return true;
        }

        static void Fade(Track t,float target,float seconds)
        {
            if(!t.source.clip) return;
            t.target=target;
            if(seconds<=0)
            {
                if(target==0) t.Stop();
                else t.fade=1;
            }
            else t.speed=1/seconds;
        }

        // A missing track fades out the previous area's audio instead of leaking it into a new room.
        public bool Loop(SoundId id,float seconds=.65f)
        {
            var bus=AudioBank.Bus(id);
            if(bus!=AudioBus.Music && bus!=AudioBus.Ambience) return false;
            if(!Has(id)) { Stop(bus,seconds); return false; }
            Track selected=null;
            foreach(var t in tracks)
            {
                if(t.bus!=bus) continue;
                if(t.source.clip && t.id==id) { selected=t; break; }
                if(selected==null || t.fade<selected.fade || !t.source.clip) selected=t;
            }
            foreach(var t in tracks)
                if(t.bus==bus && t!=selected) Fade(t,0,seconds);
            if(!selected.source.clip || selected.id!=id)
            {
                var entry=bank.Get(id);
                Begin(selected,id,entry.Choose(random,null),entry.volume,1,seconds<=0?1:0);
                if(Paused) { selected.source.Pause(); selected.suspended=true; }
            }
            Fade(selected,1,seconds);
            Apply(selected);
            return true;
        }

        void Update()
        {
            if(Paused) return;
            foreach(var t in tracks)
            {
                if(!t.source.loop || !t.source.clip || t.fade==t.target) continue;
                t.fade=Mathf.MoveTowards(t.fade,t.target,Time.unscaledDeltaTime*t.speed);
                if(t.fade<=0) t.Stop();
                else Apply(t);
            }
        }
        public void Stop(AudioBus bus,float seconds=0)
        {
            foreach(var t in tracks)
            {
                if(bus!=AudioBus.Master && bus!=t.bus) continue;
                if(t.source.loop && seconds>0) Fade(t,0,seconds);
                else t.Stop();
            }
        }
        public void ResetEncounter()
        {
            Stop(AudioBus.Effects);
            Stop(AudioBus.Voice);
            next.Clear();
            PauseWorld(false);
        }
        public void StopAll()
        {
            Stop(AudioBus.Master);
            next.Clear();
        }
        void OnDisable()
        {
            StopAll();
            SaveLevels();
        }
    }
}
