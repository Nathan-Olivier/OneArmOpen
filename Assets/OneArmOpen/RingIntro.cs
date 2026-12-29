using UnityEngine;

namespace OneArmOpen
{
    // From the lobby into the fight. The arena is always loaded, so nothing has to be waited for or swapped:
    // the camera leaves the lobby, passes the local fighter and becomes their eyes. The host holds the clock
    // until both computers have drawn the ring. Each one then counts down on its own.
    public sealed partial class RingGame
    {
        // From the first frame of the flight to the bell, and the part of it already spent in first person.
        const float IntroTime=3.4f, Landed=.7f;
        // A guest that never gets ready does not lock the host in.
        const float GiveUp=12;
        bool guestReady, wasOpening, outside;
        float openedAt;
        int introFrames, slowFrames, startedRound=-1;
        float holdSince=-1, introClock=IntroTime, fightAt=-9;
        RingMatch.Stage lastStage;
        readonly Vector3[] introFrom=new Vector3[2];

        bool Opening => phase==RingMatch.Stage.Ready && round==1;
        bool Settled => Opening && introFrames>=3;
        // The whole trip, or a cut for players and computers that want it simple.
        bool Cut => shortIntro || slowFrames>9;
        // 0 in the lobby, 1 in the fighter's eyes.
        float Flight => !Opening?1:Cut?introClock<IntroTime-.05f?1:0:1-Mathf.Clamp01((introClock-Landed)/(IntroTime-Landed));

        // Host, before every step: does the first round have to wait?
        bool WaitForBoth()
        {
            if(match.Phase!=RingMatch.Stage.Ready || match.Round!=1) { guestReady=false; holdSince=-1; return false; }
            if(introFrames>=3 && (practice || guestReady)) return false;
            if(holdSince<0) holdSince=Time.unscaledTime;
            else if(Time.unscaledTime-holdSince>GiveUp)
            {
                holdSince=-1;
                match.Wait();
                status="Your friend's game did not get ready. Try again.";
            }
            return true;
        }

        // The guest hears everything late. It opens its controls when the bell rings on the host, not when
        // the news of it arrives, so both players start at the same moment.
        void StartOnTime()
        {
            if(phase!=RingMatch.Stage.Ready && phase!=RingMatch.Stage.Fighting) startedRound=-1;
            if(phase!=RingMatch.Stage.Ready) return;
            if(startedRound==round || timer-pingMs*.0005f<=0) { startedRound=round; phase=RingMatch.Stage.Fighting; }
        }

        // Every frame, after the fighters have been placed.
        void IntroFrame(bool enter,float dt)
        {
            if(phase==RingMatch.Stage.Fighting && lastStage==RingMatch.Stage.Ready) fightAt=Time.unscaledTime;
            lastStage=phase;
            if(!Opening)
            {
                wasOpening=outside=false;
                introFrames=slowFrames=0;
                introClock=IntroTime;
                return;
            }
            if(!wasOpening)
            {
                wasOpening=true;
                openedAt=Time.unscaledTime;
                introFrames=slowFrames=0;
                introClock=IntroTime;
            }
            introFrames++;
            float real=Time.unscaledDeltaTime;
            float target=Mathf.Min(IntroTime,timer-(hosting?0:pingMs*.0005f)-Mathf.Clamp(Time.unscaledTime-lastStateTime,0,.3f));
            if(timer<IntroTime-.01f && !Paused)
            {
                if(introFrames>3 && real>.05f) slowFrames++;
                introClock-=real;
                introClock=Mathf.Abs(introClock-target)>.3f?target:Mathf.Lerp(introClock,target,1-Mathf.Exp(-5*real));
            }
            float walk=Mathf.Clamp01((IntroTime-introClock-.1f)/.7f);
            if(enter) for(int i=0;i<2;i++) introFrom[i]=new Vector3(i==0?-1:1,0,0);
            else if(introFrames==1) for(int i=0;i<2;i++) introFrom[i]=view[i].Position;
            // A hop from the place in the lobby to the place in the ring.
            for(int i=0;i<2;i++)
                if(walk<1 && (introFrom[i]-view[i].Position).sqrMagnitude>.01f)
                    shown[i]=Vector3.Lerp(introFrom[i],view[i].Position,Mathf.SmoothStep(0,1,walk))+Vector3.up*(Mathf.Sin(walk*Mathf.PI)*(Calm?.05f:.34f));
        }

        // Blends the camera from the lobby into the eye. Returns the view for this moment of the trip.
        void Fly(ref Vector3 eye,ref Quaternion look,ref float fov)
        {
            float t=Flight;
            if(t>=1) { outside=false; return; }
            LobbyView(out var from,out var fromLook,out float fromFov);
            float s=t*t*(3-2*t);
            var ahead=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            // Up and away from the lobby, round behind the fighter, then forward into the head.
            var p1=from+new Vector3(0,2.6f,-2.6f);
            var p2=eye-ahead*4.6f+Vector3.up*1.9f+Vector3.back*.9f;
            float u=1-s;
            var at=u*u*u*from+3*u*u*s*p1+3*u*s*s*p2+s*s*s*eye;
            var middle=Quaternion.LookRotation(new Vector3(0,.9f,0)-at);
            var turn=Quaternion.Slerp(fromLook,middle,Mathf.SmoothStep(0,1,t/.35f));
            look=Quaternion.Slerp(turn,look,Mathf.SmoothStep(0,1,(t-.5f)/.5f));
            fov=Mathf.Lerp(fromFov,fov,s);
            // Close to the head, first person takes over, or the camera would look at the inside of it.
            outside=(at-eye).sqrMagnitude>.95f*.95f;
            eye=at;
        }

        void LobbyView(out Vector3 at,out Quaternion look,out float fov)
        {
            at=new Vector3(-1.35f,1.8f,-4.43f);
            look=Quaternion.LookRotation(new Vector3(-1.05f,1f,.19f)-at);
            fov=Mathf.Max(43,72/Mathf.Max(.75f,ringCamera.aspect));
        }

        // The ring unpacks itself: islands dive and pop up again, ropes shoot from post to post.
        float IslandsNow()
        {
            float t=IntroTime-introClock;
            if(!Opening || Cut || Calm || t<=0) return 1;
            if(t<.22f) return Mathf.Max(.001f,1-t/.22f);
            float u=t-.55f;
            return u<=0?.001f:Mathf.Max(.001f,1-Mathf.Exp(-4.6f*u)*Mathf.Cos(8.5f*u));
        }
        float RopeNow(int rope)
        {
            float t=IntroTime-introClock;
            if(!Opening || Cut || Calm || t<=0) return 1;
            return t<.2f?1-t/.2f:Mathf.SmoothStep(0,1,(t-.6f-rope*.11f)/.3f);
        }

        GUIStyle hugeStyle;
        // 3, 2, 1 and FIGHT. Both screens count towards the same moment.
        void Countdown(float center,float h)
        {
            if(phase==RingMatch.Stage.Fighting)
            {
                float age=Time.unscaledTime-fightAt;
                if(age<.75f) Big("FIGHT!",center,h,Lime,age/.75f);
                return;
            }
            if(!Opening) return;
            if(introClock>=IntroTime-.02f)
            {
                // Only when somebody really has to wait.
                if(Time.unscaledTime-openedAt<.7f) return;
                var box=new Rect(center-190,h*.2f,380,52);
                Round(box,Panel,14);
                Text(box,hosting?guestReady?"GETTING READY":"WAITING FOR YOUR FRIEND'S GAME":"WAITING FOR THE HOST",centerStyle,Paper);
                return;
            }
            int number=Mathf.CeilToInt(introClock);
            if(number>3)
            {
                Outlined(new Rect(center-300,h*.17f,600,44),SkinNames[skins[0]]+"    VS    "+SkinNames[skins[1]],scoreStyle,Paper,1);
                return;
            }
            if(number>0) Big(CountNames[number],center,h,number==1?Amber:Paper,number-introClock);
        }
        static readonly string[] CountNames={"","1","2","3"};
        void Big(string text,float center,float h,Color color,float age)
        {
            hugeStyle??=Style(110,FontStyle.Bold,TextAnchor.MiddleCenter);
            hugeStyle.fontSize=Mathf.RoundToInt(104*(Calm?1:1+.5f*Mathf.Exp(-age*11)));
            Outlined(new Rect(center-320,h*.12f,640,170),text,hugeStyle,color,Mathf.Clamp01((1-age)*4));
        }
    }
}
