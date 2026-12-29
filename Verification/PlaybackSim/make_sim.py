import subprocess
import os,sys;S=(sys.argv[1] if len(sys.argv)>1 else '.')+'/'
cur=subprocess.run(['git','show','d02d9dd:Assets/OneArmOpen/RingPlayback.cs'],capture_output=True,text=True).stdout
old=subprocess.run(['git','show','9298c13:Assets/OneArmOpen/RingPlayback.cs'],capture_output=True,text=True).stdout
def cls(src,name):
    b=src[src.index('internal sealed class PlaybackClock'):].rstrip()
    b=b[:b.rindex('}')]
    return b.replace('PlaybackClock',name).replace('internal sealed class','class',1)
def sub(s,a,b):
    assert s.count(a)==1,(s.count(a),a); return s.replace(a,b)
peer=sub(cur,'if(frameBest>lastBest-.004f) draining=now;','if(frameBest>lastBest-.004f && now>=draining-Drain+.25) draining=now;')
mine=sub(cur,'''                        if(frameBest>lastBest-.004f) draining=now;
                        lastBest=frameBest;''','''                        if(frameBest<lastBest-.004f) { lastBest=frameBest; improved=now; }
                        else if(now-improved>Quiet) draining=now;''')
mine=sub(mine,'                    lastBest=float.MaxValue;','                    lastBest=float.MaxValue;\n                    improved=now;')
mine=sub(mine,'lastPause, draining;','lastPause, draining, improved;'); mine=sub(mine,'const double Drain=1;','const double Drain=1, Quiet=.25;')
far=sub(mine,'else if(now-improved>Quiet) draining=now;','else if(now-improved>(lastBest>normal+.25f?Drain:Quiet)) draining=now;')
far=sub(far,'                    improved=now;\n','                    improved=now;\n                    normal=fastest;\n') if far.count('                    improved=now;\n')==1 else far
far=sub(far,'float fastest,','float normal, fastest,')
long=far.replace('if(frame!=lastFrame && now<draining)','if(frame!=lastFrame && now<draining)').replace('improved=now; }','improved=now; draining=Math.Max(draining,now+Quiet*2); }')
main='''
delegate void H(double a,double b,int f); delegate double A(double n,float d);
static class P
{
  static (H,A,Func<double>) Make(int k)
  {
    if(k==0){var c=new V051();return (c.Hear,c.Advance,()=>c.Delay);} if(k==1){var c=new V060();return (c.Hear,c.Advance,()=>c.Delay);}
    if(k==2){var c=new Peer();return (c.Hear,c.Advance,()=>c.Delay);} if(k==3){var c=new Mine();return (c.Hear,c.Advance,()=>c.Delay);} if(k==4){var c=new Far();return (c.Hear,c.Advance,()=>c.Delay);} var d=new Lng();return (d.Hear,d.Advance,()=>d.Delay);
  }
  static (double peak,double slow,double back) Run(int k,double stall,double[] cuts,double drain,double slower,int seed)
  {
    var (hear,adv,delay)=Make(k);var rng=new System.Random(seed);var q=new List<(double at,double t)>();const double S0=12;
    for(int i=0;i<1000;i++){double t=i*.02,at=t+.05+rng.NextDouble()*.005+(t>S0?slower:0);
      // One queue, in order: live updates wait behind the old ones until the pile is gone.
      double end=S0+stall+drain;
      if(at>S0&&at<end){double u=(at-S0)/(end-S0);int g=0;while(g<cuts.Length&&u>cuts[g])g++;at=Math.Max(at,S0+stall+(cuts.Length==0?0:g*drain/cuts.Length));}
      if(q.Count>0)at=Math.Max(at,q[q.Count-1].at);
      q.Add((at,t));}
    double last=0,peak=0,slow=0,back=0,usual=0;int n=0;double newest=-1;
    for(int f=0;f<1140;f++){double now=f/60d;while(n<q.Count&&q[n].at<=now){if(q[n].t>newest){newest=q[n].t;hear(now,q[n].t,f);}n++;}if(n==0)continue;double s=adv(now,1/60f),d=delay();
      if(f==690)usual=d;if(f>690){peak=Math.Max(peak,d-usual);if(d-usual>.1)slow+=1/60d;back=Math.Max(back,last-s);}last=s;}
    return (peak,slow,back);
  }
  static void Main()
  {
    string[] names={"v0.5.1","v0.6.0","peer","mine","far","far+"};
    Console.WriteLine("reviewer case: 1,1,34,27 updates per frame after 1.2 s");
    for(int k=0;k<6;k++){var r=Run(k,1.2,new[]{1/63.0,2/63.0,36/63.0},3/60.0,0,3);Console.WriteLine($"  {names[k]}: {r.peak*1000:0} ms extra");}
    foreach(double drain in new[]{.05,.1,.2,.4,.6})foreach(double slower in new[]{0,.15})
    {
      Console.WriteLine($"backlog over {drain*1000:0} ms, line {(slower>0?"150 ms slower afterwards":"unchanged")}");
      for(int k=0;k<6;k++){int bad=0,all=0;double worst=0,back=0,slow=0;var rng=new System.Random(77);
        for(int z=0;z<300;z++){double stall=new[]{.3,.5,.8,1.2,2.0}[z%5];int parts=Math.Max(2,(int)Math.Round(drain*60));var cuts=new double[parts];
          for(int c=0;c<parts;c++){double u=rng.NextDouble();cuts[c]=z%3==0?u:z%3==1?u*u*u:1-u*u*u;}Array.Sort(cuts);
          var r=Run(k,stall,cuts,drain,slower,z);all++;if(r.peak-slower>.05)bad++;worst=Math.Max(worst,r.peak-slower);back=Math.Max(back,r.back);slow=Math.Max(slow,r.slow);}
        Console.WriteLine($"  {names[k],-7} over 50 ms extra: {100.0*bad/all,3:0}%  worst {worst*1000,5:0} ms{(back>0?"  JUMPS BACK":"")}");}
    }
  }
}'''
open(S+'Program.cs','w').write('using System;using System.Collections.Generic;\nstatic class Mathf{public static float Min(float a,float b)=>Math.Min(a,b);public static int Min(int a,int b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);}\n'+'\n'.join(cls(s,n) for s,n in ((old,'V051'),(cur,'V060'),(peer,'Peer'),(mine,'Mine'),(far,'Far'),(long,'Lng')))+main)
