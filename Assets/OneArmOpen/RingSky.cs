using UnityEngine;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        AudioSource speaker;
        readonly AudioClip[] clips=new AudioClip[5];
        void BuildEffects()
        {
            // Off for now in Resources/Impact.asset. Switch it on there to bring every sound back.
            if(!feedback.soundEffects || AudioSettings.outputSampleRate<=0) return;
            speaker=gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            speaker.spatialBlend=0;
            var noise=new System.Random(341);
            const int rate=24000;
            float[] lengths={.23f,.32f,.105f,.09f,.64f};
            for(int n=0;n<clips.Length;n++)
            {
                var samples=new float[(int)(lengths[n]*rate)];
                float low=0,phase=0;
                for(int i=0;i<samples.Length;i++)
                {
                    float t=i/(float)samples.Length;
                    float f=n==1?58+170*Mathf.Exp(-22*t):n==2?250+155*t:n==4?740-620*t:94;
                    phase+=Mathf.PI*2*f/rate;
                    float hiss=(float)noise.NextDouble()*2-1;
                    low=Mathf.Lerp(low,hiss,n==0?.183f:.28f);
                    float sample=n==0 ? low*Mathf.Sin(t*Mathf.PI)*.65f :
                        n==1 ? (.63f*Mathf.Sin(phase)+low*.46f)*Mathf.Exp(-6*t) :
                        n==4 ? .115f*Mathf.Sin(phase)*Mathf.Sin(t*Mathf.PI) :
                        (n==2?.29f:.115f)*(Mathf.Sin(phase)+low)*Mathf.Exp(-7*t);
                    samples[i]=sample*Mathf.Clamp01(t*64);
                }
                clips[n]=AudioClip.Create("Ring effect "+n,samples.Length,1,rate,false);
                clips[n].SetData(samples,0);
            }
        }
        void PlayEffect(int id,float gain=1)
        {
            if(feedback.soundEffects && speaker && clips[id]) speaker.PlayOneShot(clips[id],.68f*gain);
        }
        void DisposeEffects()
        {
            foreach(var clip in clips) if(clip) Destroy(clip);
        }
    }
}
