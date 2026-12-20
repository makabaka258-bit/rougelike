using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apollo.Audio
{
    public sealed class AudioBank : ScriptableObject
    {
        public const string ResourceName="ApolloAudio";

        [Serializable]
        public sealed class Entry
        {
            public SoundId id;
            public AudioClip clip;
            public AudioClip[] variants=Array.Empty<AudioClip>();
            [Range(0,1)] public float volume=1;
            [Range(0,.3f)] public float pitchVariation;
            [Min(0)] public float cooldown=.032f;

            public bool Assigned
            {
                get
                {
                    if(clip) return true;
                    foreach(var v in variants) if(v) return true;
                    return false;
                }
            }

            // Sample all non-empty slots uniformly, excluding the last clip where possible.
            public AudioClip Choose(System.Random random,AudioClip last)
            {
                AudioClip choice=null;
                int count=0;
                void Consider(AudioClip item)
                {
                    if(item && item!=last && random.Next(++count)==0) choice=item;
                }
                Consider(clip);
                foreach(var item in variants) Consider(item);
                if(choice) return choice;
                if(clip) return clip;
                foreach(var item in variants) if(item) return item;
                return null;
            }
        }

        [SerializeField] List<Entry> entries=new();
        Dictionary<SoundId,Entry> index;
        void OnValidate()=>index=null;

        public Entry Get(SoundId id)
        {
            if(index==null)
            {
                index=new();
                foreach(var item in entries) index[item.id]=item;
            }
            return index.TryGetValue(id,out var value)?value:null;
        }

        public static AudioBus Bus(SoundId id)=>((int)id/100) switch
        {
            3=>AudioBus.Music,4=>AudioBus.Ambience,5=>AudioBus.Voice,6=>AudioBus.UI,
            _=>AudioBus.Effects
        };

#if UNITY_EDITOR
        public bool Populate()
        {
            int before=entries.Count;
            var known=new HashSet<SoundId>();
            foreach(var e in entries) known.Add(e.id);
            foreach(SoundId id in Enum.GetValues(typeof(SoundId)))
                if(known.Add(id)) entries.Add(new Entry{id=id,cooldown=id==SoundId.VoiceAttack?.8f:.032f});
            index=null;
            return before!=entries.Count;
        }
#endif
    }
}
