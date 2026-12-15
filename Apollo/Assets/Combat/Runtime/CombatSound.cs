using UnityEngine;

namespace Apollo.Combat
{
    public enum Cue { Reap, Cut, Shot, Note, Hit, Heavy, Hurt, Kill, Draw, Full, Morph, Dodge, Warn }

    // Local synthesis keeps the prototype self-contained. Audio never consumes gameplay RNG.
    public sealed class CombatSound : MonoBehaviour
    {
        const int Rate=24000;
        AudioClip[,] clips;
        AudioSource source;
        CombatTuning settings;
        readonly System.Random random=new(731);
        double[] next;
        public int PlayCount { get; private set; }
        public void Setup(Camera camera,CombatTuning tuning)
        {
            settings=tuning;
            if(!camera.GetComponent<AudioListener>() && !FindAnyObjectByType<AudioListener>())
                camera.gameObject.AddComponent<AudioListener>();
            if(source) return;
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            int count=System.Enum.GetValues(typeof(Cue)).Length;
            next=new double[count];
            clips=new AudioClip[count,3];
            for(int i=0;i<count;i++)
                for(int v=0;v<3;v++) clips[i,v]=Make((Cue)i,v);
        }

        AudioClip Make(Cue cue,int variant)
        {
            // Start frequency, end frequency, length, amount of filtered noise.
            (float start,float end,float duration,float air)=cue switch
            {
                Cue.Reap=>(190,58,.23f,.85f), Cue.Cut=>(400,125,.115f,.9f),
                Cue.Shot=>(720,170,.135f,.46f), Cue.Note=>(440,440,.32f,.025f),
                Cue.Hit=>(330,72,.115f,.55f), Cue.Heavy=>(190,38,.21f,.45f),
                Cue.Hurt=>(170,55,.26f,.66f), Cue.Kill=>(720,210,.27f,.33f),
                Cue.Draw=>(145,680,.5f,.12f), Cue.Full=>(880,880,.27f,.02f),
                Cue.Morph=>(265,1120,.18f,.23f), Cue.Dodge=>(280,90,.145f,.95f),
                _=>(560,840,.16f,.09f)
            };
            float pitch=cue==Cue.Note ? new[]{1f,1.25f,1.5f}[variant] : 1+(variant-1)*.045f;
            var samples=new float[(int)(duration*Rate)];
            float phase=0,noise=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/samples.Length;
                phase+=2*Mathf.PI*Mathf.Lerp(start,end,t)*pitch/Rate;
                noise=Mathf.Lerp(noise,(float)random.NextDouble()*2-1,.3f);
                float envelope=Mathf.Min(1,t*(air>.8f?3:55))*(1-t)*(1-t);
                float tone=Mathf.Sin(phase)*.68f+Mathf.Sin(phase*2.01f)*.23f;
                samples[i]=Mathf.Clamp(Mathf.Lerp(tone,noise*1.65f,air)*envelope,-1,1);
            }
            var clip=AudioClip.Create(cue.ToString(),samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        public void Play(Cue cue)
        {
            int index=(int)cue;
            if(!source || settings.volume<=0 || AudioSettings.dspTime<next[index]) return;
            next[index]=AudioSettings.dspTime+.032;
            float weight=cue is Cue.Heavy or Cue.Kill or Cue.Hurt ? .85f : cue==Cue.Warn ? .29f : .47f;
            source.PlayOneShot(clips[index,random.Next(3)],weight*settings.volume);
            PlayCount++;
        }
        void OnDestroy()
        {
            if(clips!=null) foreach(var clip in clips) if(clip) Destroy(clip);
        }
    }
}
