using Unity.Netcode;
using UnityEngine;

namespace OneArmOpen
{
    // Host state on the wire. Values are packed to the precision a player can see.
    // Any change to order, size or scale needs a new ProtocolVersion.
    public sealed partial class RingGame
    {
        const int HeaderBytes=34, FighterBytes=113+RingBody.N*7;
        const int StateBytes=HeaderBytes+2*FighterBytes;
        const float Metres=2048, Place=1024, Joint=8192, Speed=1024, Unit=8192, Lean=16384, Sway=4096, Degrees=256, Turn=512, Breath=100;

        static void Put(FastBufferWriter w,float value,float scale)
            => w.WriteValueSafe((short)Mathf.Clamp(Mathf.RoundToInt(value*scale),-32767,32767));
        static float Take(FastBufferReader r,float scale)
        {
            r.ReadValueSafe(out short raw);
            return raw/scale;
        }
        static void Put3(FastBufferWriter w,Vector3 v,float scale) { Put(w,v.x,scale); Put(w,v.y,scale); Put(w,v.z,scale); }
        static Vector3 Take3(FastBufferReader r,float scale) => new Vector3(Take(r,scale),Take(r,scale),Take(r,scale));
        static void PutFlat(FastBufferWriter w,Vector3 v,float scale) { Put(w,v.x,scale); Put(w,v.z,scale); }
        static Vector3 TakeFlat(FastBufferReader r,float scale) => new Vector3(Take(r,scale),0,Take(r,scale));
        static void PutHeading(FastBufferWriter w,Vector3 v) => Put(w,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,180);
        static Vector3 TakeHeading(FastBufferReader r) => Quaternion.Euler(0,Take(r,180),0)*Vector3.forward;
        static void PutByte(FastBufferWriter w,int value) => w.WriteValueSafe((byte)Mathf.Clamp(value,0,255));
        static int TakeByte(FastBufferReader r) { r.ReadValueSafe(out byte raw); return raw; }

        static int StepsLeft(float seconds) => Mathf.CeilToInt(seconds/RingMatch.Step-.01f);

        static void WriteFighter(FastBufferWriter w,RingMatch.Fighter p)
        {
            Put3(w,p.Position,Place);
            PutHeading(w,p.Facing);
            Put(w,p.Stride,Unit);
            Put(w,p.Pitch,Degrees);
            Put3(w,p.Velocity,Speed);
            PutFlat(w,p.Tilt,Lean);
            PutFlat(w,p.TiltRate,Sway);
            Put(w,p.Swing,Unit);
            PutHeading(w,p.StrikeDir);
            Put(w,p.StrikePitch,Degrees);
            Put(w,p.SwingSpeed,Sway);
            Put(w,p.Energy,Breath);
            Put(w,p.Teeter,Unit);
            Put(w,p.Recover,Unit);
            Put3(w,p.Anchor,Metres);
            Put(w,p.Down,Metres);
            Put(w,p.DownDuration,Metres);
            Put(w,p.Charge,Unit);
            Put(w,p.Link,Unit);
            Put(w,p.Open,Unit);
            Put(w,p.Recoil,Unit);
            Put(w,p.Progress,Degrees);
            Put(w,p.Stun,Degrees);
            Put3(w,p.Body.Rotation,Turn);
            w.WriteValueSafe(p.Cards);
            w.WriteValueSafe((ushort)p.AttackId);
            w.WriteValueSafe((ushort)p.ResolvedId);
            w.WriteValueSafe((ushort)p.Click);
            w.WriteValueSafe((ushort)p.BufferClick);
            PutByte(w,(p.Guard?1:0)|(p.Sprinting?2:0)|(p.Spared?4:0));
            PutByte(w,p.HP);
            PutByte(w,p.Grip);
            PutByte(w,(int)p.Gear);
            PutByte(w,p.GuardCount);
            PutByte(w,p.Worked);
            PutByte(w,p.Choice+1);
            PutByte(w,p.Body.LastZone+1);
            for(int k=0;k<3;k++) PutByte(w,p.Offers[k]);
            PutByte(w,(int)p.Kind);
            PutByte(w,(int)p.Outcome);
            PutByte(w,p.Depth);
            // A click before the arm is ready waits here.
            PutByte(w,p.Buffer>0?(int)p.Buffered:0);
            PutByte(w,StepsLeft(p.Buffer));
            PutByte(w,StepsLeft(p.Slide));
            PutByte(w,StepsLeft(p.Dash));
            PutByte(w,StepsLeft(p.DashWait));
            PutByte(w,StepsLeft(p.RamRest));
            PutByte(w,StepsLeft(p.RestDelay));
            PutByte(w,StepsLeft(p.Armed));
            PutByte(w,(int)p.State);
            PutByte(w,(int)p.Cause);
            PutByte(w,p.Need);
            PutByte(w,Mathf.RoundToInt(p.Body.Support*200));
            PutByte(w,p.HitCount);
            PutByte(w,p.HitTotal);
            PutByte(w,p.HitDepth);
            PutByte(w,(int)p.HitKind|(int)p.HitResult<<4);
            for(int k=0;k<3;k++) PutByte(w,128+Mathf.RoundToInt(p.HitSpot[k]*256));
            for(int k=0;k<RingBody.N;k++)
            {
                w.WriteValueSafe(p.Body.Injury[k]);
                Put3(w,p.Body.Point[k],Joint);
            }
        }

        static void ReadFighter(FastBufferReader r,RingMatch.Fighter p)
        {
            p.Position=Take3(r,Place);
            p.Facing=TakeHeading(r);
            p.Stride=Take(r,Unit);
            p.Pitch=Take(r,Degrees);
            p.Velocity=Take3(r,Speed);
            p.Tilt=TakeFlat(r,Lean);
            p.TiltRate=TakeFlat(r,Sway);
            p.Swing=Take(r,Unit);
            p.StrikeDir=TakeHeading(r);
            p.StrikePitch=Take(r,Degrees);
            p.SwingSpeed=Take(r,Sway);
            p.Energy=Take(r,Breath);
            p.Teeter=Take(r,Unit);
            p.Recover=Take(r,Unit);
            p.Anchor=Take3(r,Metres);
            p.Down=Take(r,Metres);
            p.DownDuration=Take(r,Metres);
            p.Charge=Take(r,Unit);
            p.Link=Take(r,Unit);
            p.Open=Take(r,Unit);
            p.Recoil=Take(r,Unit);
            p.Progress=Take(r,Degrees);
            p.Stun=Take(r,Degrees);
            p.Body.Rotation=Take3(r,Turn);
            r.ReadValueSafe(out p.Cards);
            r.ReadValueSafe(out ushort attack); p.AttackId=attack;
            r.ReadValueSafe(out ushort resolved); p.ResolvedId=resolved;
            r.ReadValueSafe(out ushort click); p.Click=click;
            r.ReadValueSafe(out ushort waitingClick); p.BufferClick=waitingClick;
            int stance=TakeByte(r);
            p.Guard=(stance&1)!=0;
            p.Sprinting=(stance&2)!=0;
            p.Spared=(stance&4)!=0;
            p.HP=TakeByte(r);
            p.Grip=TakeByte(r);
            p.Gear=(Kit)TakeByte(r);
            p.GuardCount=TakeByte(r);
            p.Worked=TakeByte(r);
            p.Choice=TakeByte(r)-1;
            p.Body.LastZone=TakeByte(r)-1;
            for(int k=0;k<3;k++) p.Offers[k]=TakeByte(r);
            p.Kind=(PunchKind)TakeByte(r);
            p.Outcome=(Result)TakeByte(r);
            p.Depth=TakeByte(r);
            p.Buffered=(RingMatch.Move)TakeByte(r);
            p.Buffer=TakeByte(r)*RingMatch.Step;
            p.Slide=TakeByte(r)*RingMatch.Step;
            p.Dash=TakeByte(r)*RingMatch.Step;
            p.DashWait=TakeByte(r)*RingMatch.Step;
            p.RamRest=TakeByte(r)*RingMatch.Step;
            p.RestDelay=TakeByte(r)*RingMatch.Step;
            p.Armed=TakeByte(r)*RingMatch.Step;
            p.State=(Footing)TakeByte(r);
            p.Cause=(Defeat)TakeByte(r);
            p.Need=TakeByte(r);
            p.Body.Support=TakeByte(r)/200f;
            p.HitCount=TakeByte(r);
            p.HitTotal=TakeByte(r);
            p.HitDepth=TakeByte(r);
            int struck=TakeByte(r);
            p.HitKind=(PunchKind)(struck&15);
            p.HitResult=(Result)(struck>>4);
            for(int k=0;k<3;k++) p.HitSpot[k]=(TakeByte(r)-128)/256f;
            for(int k=0;k<RingBody.N;k++)
            {
                r.ReadValueSafe(out p.Body.Injury[k]);
                p.Body.Point[k]=Take3(r,Joint);
            }
        }
    }
}
