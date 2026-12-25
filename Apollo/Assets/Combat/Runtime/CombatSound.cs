using UnityEngine;
using Apollo.Audio;

namespace Apollo.Combat
{
    public enum Cue { Reap, Cut, Shot, Note, Hit, Heavy, Hurt, Kill, Draw, Full, Morph, Dodge, Warn }

    // Maps combat actions to configurable slots. Empty legacy slots retain their synthetic cues.
    public sealed class CombatSound : MonoBehaviour
    {
        const int Rate=24000;
        AudioClip[,] clips;
        CombatTuning settings;
        readonly System.Random random=new(731);
        public GameAudio Manager { get; private set; }
        public int PlayCount=>Manager ? Manager.PlayCount : 0;
        static readonly SoundId[] weaponBases={SoundId.ScytheOne,SoundId.BowOne,SoundId.BladesOne,SoundId.LyreOne};
        static readonly Cue[] weaponFallbacks={Cue.Reap,Cue.Shot,Cue.Cut,Cue.Note};

        public void Setup(Camera camera,CombatTuning tuning)
        {
            settings=tuning;
            if(!camera.GetComponent<AudioListener>() && !FindAnyObjectByType<AudioListener>())
                camera.gameObject.AddComponent<AudioListener>();
            if(!Manager) Manager=GameAudio.GetOrCreate();
            clips??=new AudioClip[System.Enum.GetValues(typeof(Cue)).Length,3];
        }

        public void WeaponAction(int model,Strike strike,int stage)
        {
            if(model>=4 && model<=15)
            {
                // New forms share one swing across normal stages and dash attacks.
                var action=strike switch { Strike.Special=>1, Strike.Morph=>2, _=>0 };
                var sound=SoundId.GreatswordAttack+(model-4)*3+action;
                if(Manager.Has(sound)) Manager.Play(sound,settings.volume);
                else Play(strike==Strike.Morph ? Cue.Morph : Cue.Cut);
                Manager.Play(SoundId.VoiceAttack);
                return;
            }
            if(model<0 || model>=weaponBases.Length) { Play(Cue.Note); return; }
            int offset=strike switch
            {
                Strike.Special=>4, Strike.Dash=>5, Strike.Morph=>6,
                _=>Mathf.Clamp(stage-1,0,3)
            };
            var id=weaponBases[model]+offset;
            if(Manager.Has(id)) Manager.Play(id,settings.volume);
            else Play(weaponFallbacks[model]);
            Manager.Play(SoundId.VoiceAttack);
        }

        public void Footstep(bool walking) =>
            Manager.Play(walking ? SoundId.WalkStep : SoundId.RunStep,settings.volume);

        public void PoseidonAction(PoseidonDuel.Move move)
        {
            var id=SoundId.SeaWall+(int)move;
            if(Manager.Has(id)) Manager.Play(id,settings.volume);
            else Play(Cue.Warn);
            if(move==PoseidonDuel.Move.Atlantis) Manager.Play(SoundId.VoiceAtlantis);
            if(move==PoseidonDuel.Move.Symphony) Manager.Play(SoundId.VoiceSymphony);
        }

        public void Play(Cue cue)
        {
            var id=(SoundId)cue;
            if(Manager.Has(id)) { Manager.Play(id,settings.volume); return; }
            PlaySynthetic(cue);
        }

        // Secondary boss impacts must not borrow the player's custom weapon recordings.
        public void PlaySynthetic(Cue cue)
        {
            int index=(int)cue, variant=random.Next(3);
            if(!clips[index,variant]) clips[index,variant]=Make(cue,variant);
            float weight=cue is Cue.Heavy or Cue.Kill or Cue.Hurt ? .85f : cue==Cue.Warn ? .29f : .47f;
            Manager.OneShot((SoundId)cue,clips[index,variant],weight*settings.volume,.032f);
        }

#if UNITY_EDITOR || DEBUG
        internal AudioClip Sample(Cue cue)
        {
            int index=(int)cue;
            if(!clips[index,0]) clips[index,0]=Make(cue,0);
            return clips[index,0];
        }
#endif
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
        void OnDestroy()
        {
            if(clips!=null) foreach(var clip in clips) if(clip) Destroy(clip);
        }
    }
}
