using UnityEngine;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        bool holdRecover, localRecover, lastSentRecover;
        float recoverLock, pressFlash, botPress;

        void LoadRecovery() => holdRecover=PlayerPrefs.GetInt("recover.hold",0)!=0;

        // Returns true while the local fighter is on the floor and hand controls are off.
        bool ReadRecovery()
        {
            var me=view[LocalIndex];
            if(!me.Floored) return false;
            powerHeld=false;
            recoverLock=Time.unscaledTime+.35f;
            if(me.State!=Footing.Downed) return true;
            localRecover=holdRecover && Held(Act.GetUp);
            if(!holdRecover && Pressed(Act.GetUp))
            {
                pressFlash=1;
                SendAction(RingMatch.Move.Recover);
            }
            if(Pressed(Act.Grab)) SendAction(RingMatch.Move.Grip);
            else if(Pressed(Act.Drop)) SendAction(RingMatch.Move.Release);
            return true;
        }

        // A steady human-like rhythm. The computer follows the same count and limits.
        bool SparRecovery(RingMatch.Fighter bot)
        {
            if(!bot.Floored) { botPress=.45f; return false; }
            bot.Input=Vector2.zero;
            bot.GuardHeld=false;
            botPress-=RingMatch.Step;
            if(bot.State==Footing.Downed && botPress<=0)
            {
                match.Queue(1,RingMatch.Move.Recover);
                botPress=.2f+.06f*Mathf.Sin(match.Clock*7.3f+match.Round);
            }
            return true;
        }

        // Only while the local fighter is on the floor: which button, how far, how long.
        void RecoveryPrompt(RingMatch.Fighter me,float center,float w,float h)
        {
            pressFlash=Mathf.MoveTowards(pressFlash,0,Time.unscaledDeltaTime*3);
            bool rising=me.State==Footing.Recovering;
            float press=Calm?0:pressFlash;
            var box=new Rect(center-226,h*.5f+44,452,138);
            // Beside the list of controls, not on top of it.
            var list=ControlBox(w,h);
            if(list.width>0) box.x=Mathf.Min(box.x,list.x-463);
            Color accent=rising?Lime:me.Down<2.5f?Red:Amber;
            Round(new Rect(box.x-3,box.y-3,box.width+6,box.height+6),Vivid(accent),19);
            Round(box,Panel,16);
            string key=CapOf(Act.GetUp);
            // The key itself, pushed in with every press.
            var cap=new Rect(box.x+18,box.y+20+press*4,82,60);
            if(!rising)
            {
                Round(new Rect(cap.x,box.y+28,cap.width,60),Muted,12);
                Round(cap,Vivid(Color.Lerp(Paper,accent,press*.7f)),12);
                Text(cap,key,Fitting(key,buttonStyle,cap.width),Ink);
            }
            float x=rising?box.x+18:box.x+118, width=box.xMax-18-x;
            Text(new Rect(x,box.y+12,width-70,26),rising?"YOU'RE UP!":me.Need>=13?"HEAVY KNOCKDOWN":me.Need>=9?"KNOCKED DOWN":"YOU FELL",labelStyle,Paper);
            if(!rising)
                Text(new Rect(box.xMax-98,box.y+8,80,34),me.Down.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture),scoreStyle,accent);
            int need=Mathf.Max(1,me.Need), done=rising?need:Mathf.Clamp(Mathf.FloorToInt(me.Progress),0,need);
            Text(new Rect(x,box.y+38,width,22),rising?"Getting back on your feet":holdRecover?"HOLD  "+key+"  TO GET UP":
                "TAP  "+key+"  FAST   /   "+(need-done)+" TO GO",smallStyle,accent);
            // One block per press.
            float block=width/need;
            for(int i=0;i<need;i++)
                Round(new Rect(x+i*block,box.y+66,block-2,22),i<done?Vivid(Color.Lerp(accent,Color.white,press*.5f)):Rail,4);
            var time=new Rect(box.x+18,box.y+99,box.width-36,5);
            Round(time,Rail,2.5f);
            if(!rising) Level(time,me.Down/Mathf.Max(.1f,me.DownDuration),accent,2.5f);
            Text(new Rect(box.x+18,box.y+110,box.width-36,20),rising?"":(me.Grip==2?holdHint:me.FreeGrab?floorHint:edgeHint)
                +(holdRecover?"":"        ESC  OPTIONS: HOLD INSTEAD"),micro,Muted);
        }

        string RoundCause()
        {
            if(winner<0) return "NO POINT. REPLAY THE ROUND";
            return view[1-winner].Cause switch
            {
                Defeat.RingOut=>"RING-OUT",
                Defeat.Technical=>1-winner==LocalIndex?"OUT OF TIME ON THE FLOOR":"TECHNICAL KNOCKOUT",
                _=>"KNOCKOUT"
            };
        }
    }
}
