using System;
using UnityEngine;

namespace OneArmOpen
{
    // Chooses how far behind the newest host update the rival is drawn. A steady line stays
    // close to live, a jittery one waits a little longer instead of stuttering.
    internal sealed class PlaybackClock
    {
        const int Window=100, Recent=25;
        // Longer silence than this is a pause, not the normal bunching of a slow host.
        // Pauses that keep coming are how this line works, and the rival has to wait for them.
        const double Pause=.1, Rare=1;
        // What piled up during a pause may take some frames to come in, this long at most.
        const double Drain=1;
        // The pile is gone after this long without fresher news. A short gap inside it proves nothing.
        const double Quiet=.25;
        // No line works in bunches this far apart, so this is a pause however recent the last one was.
        const double Long=.5;
        readonly float[] offsets=new float[Window], sorted=new float[Window];
        int count, head, lastFrame;
        bool settling;
        float fastest, normal, frameBest, lastBest;
        double zero, lastHeard, lastPause, draining, improved;
        // Seconds. Delay moves towards Target.
        internal double Delay { get; private set; }
        internal double Target { get; private set; }
        internal float Jitter { get; private set; }

        internal void Forget() { count=head=0; settling=false; Delay=Target=0; Jitter=0; }

        // One host update arrived: `time` on the host's clock, `now` on this computer's.
        internal void Hear(double now,double time,int frame)
        {
            if(count==0) zero=now-time;
            float offset=(float)(now-time-zero);
            // After a pause many updates arrive at once, or over a few frames. Only the freshest
            // says anything about the line. The rest are old news and must not add delay.
            bool merge=false;
            if(count==0) { draining=now; frameBest=float.MaxValue; lastPause=now-Rare; }
            else
            {
                bool paused=frame!=lastFrame && now-lastHeard>Pause;
                if(paused && (now-lastPause>Rare || now-lastHeard>Long))
                {
                    draining=now+Drain;
                    lastBest=float.MaxValue;
                    improved=now;
                    normal=fastest;
                }
                else
                {
                    if(frame!=lastFrame && now<draining)
                    {
                        if(frameBest<lastBest-.004f) { lastBest=frameBest; improved=now; }
                        // News still far older than before the pause means there is more to come.
                        else if(now-improved>(lastBest>normal+(float)Quiet?Drain:Quiet)) draining=now;
                    }
                    merge=now<draining;
                }
                if(frame!=lastFrame) frameBest=float.MaxValue;
                if(paused) lastPause=now;
            }
            frameBest=Mathf.Min(frameBest,offset);
            lastHeard=now;
            if(merge) offsets[Back(1)]=Mathf.Min(offsets[Back(1)],offset);
            else
            {
                offsets[head]=offset;
                head=(head+1)%Window;
                count=Mathf.Min(count+1,Window);
            }
            lastFrame=frame;
            fastest=float.MaxValue;
            float slowest=float.MinValue;
            for(int k=1;k<=Mathf.Min(count,Recent);k++)
            {
                fastest=Mathf.Min(fastest,offsets[Back(k)]);
                slowest=Mathf.Max(slowest,offsets[Back(k)]);
            }
            // Late enough that nine updates in ten have arrived, or all of the last half second.
            Array.Copy(offsets,sorted,count);
            Array.Sort(sorted,0,count);
            float late=sorted[Mathf.Min(count-1,(int)(count*.9f))];
            Target=count<Recent?late:Mathf.Min(late,slowest);
            Jitter=(late-sorted[(int)(count*.1f)])*1000;
            settling|=count<10;
        }
        int Back(int k) => (head-k+Window)%Window;

        // Host time to draw now. The delay drifts, faster when it is far off, so time never jumps.
        internal double Advance(double now,float dt)
        {
            // Jump only when even the fastest recent update is late: the line itself became slower.
            // Judged once a frame, after everything that came in with it.
            if(settling || count>=Recent && fastest-Delay>.2) Delay=Target;
            settling=false;
            double off=Target-Delay;
            Delay=off>0?Math.Min(Target,Delay+dt*Math.Max(.08,off)):Math.Max(Target,Delay-dt*Math.Max(.05,Math.Min(.9,-off*1.2)));
            return now-zero-Delay;
        }
    }
}
