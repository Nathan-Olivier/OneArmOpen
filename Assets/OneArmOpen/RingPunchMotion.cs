using UnityEngine;

namespace OneArmOpen
{
    // Same curve for the host's joint targets and the local view glove.
    internal readonly struct PunchMotion
    {
        internal readonly float Wind, Reach, Twist, Lean, Dip;
        readonly Vector3 arc;
        internal PunchMotion(PunchKind kind,float swing,float charge,float recoil)
        {
            var spec=PunchSpec.For(kind);
            float early=Mathf.Clamp01((RingMatch.SwingLength-swing)/(RingMatch.SwingLength-spec.Contact));
            float late=1-Mathf.Clamp01(swing/spec.Contact);
            float load=Mathf.SmoothStep(0,1,Mathf.Clamp01(charge/RingMatch.LoadThreshold));
            float coil=Mathf.Sin(Mathf.PI*Mathf.Clamp01(early*1.42f));
            if(kind==PunchKind.Charged && swing>spec.Contact)coil=1-early;
            Wind=swing>0?coil:load;
            Reach=swing<=0?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1,early))
                 *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.69f,late)));
            float through=Mathf.Sin(Mathf.PI*Mathf.Clamp01(late*2.2f));
            float drive=charge>0?1.32f:spec.Twist;
            Lean=drive*(Reach+.19f*through-.25f*recoil);
            Twist=drive*(.81f*Wind-Reach-.42f*through+.32f*recoil);
            Dip=.047f*Wind*drive;
            arc=new Vector3(.138f,.128f,-.18f)*Wind;
            switch(charge>0?PunchKind.Charged:kind)
            {
                case PunchKind.Jab:
                    arc*=.34f;
                    break;
                case PunchKind.Hook:
                    arc+=new Vector3(.38f*Wind-.44f*through,.045f*Reach,-.13f*Wind);
                    break;
                case PunchKind.Uppercut:
                    Dip+=.1f*Wind-.046f*Reach;
                    arc+=new Vector3(-.18f*Wind,-.48f*Wind+.19f*through,-.09f*Reach);
                    break;
                case PunchKind.Overhand:
                case PunchKind.Charged:
                    arc+=new Vector3(.09f*Wind,.34f*Wind-.32f*through,-.09f*Wind);
                    break;
                case PunchKind.Running:
                    arc+=new Vector3(-.1f,.02f,.07f)*Reach;
                    break;
            }
            arc+=new Vector3(-.084f*Mathf.Sin(Reach*Mathf.PI),-.035f*recoil,-.105f*recoil);
        }

        internal Vector3 Glove(float armLoss,float radius,bool firstPerson)
        {
            Vector3 ready=firstPerson?new Vector3(.418f,-.329f,.824f):new Vector3(.408f,-.33f,.77f);
            ready.y-=armLoss*.095f;
            return Vector3.Lerp(ready,new Vector3(.064f,-.06f,1.39f+(radius-1.92f)*.73f),Reach)+arc*(firstPerson?.6f:1);
        }
    }

    internal sealed partial class RingBody
    {
        PunchMotion motion;
        readonly float[] relax=new float[N];
        readonly float[] healing=new float[N];

        internal void KickHand(Vector3 direction,float recoil)
        {
            speed[(int)Zone.Hand]-=direction*(4.6f*recoil);
            speed[(int)Zone.Shoulder]-=direction*(1.8f*recoil);
        }

        // Only regions struck recently have a delay. Health does not regenerate.
        internal void Heal()
        {
            for(int i=0;i<N;i++)
            {
                if(Injury[i]==0)continue;
                if(relax[i]>0){relax[i]-=RingMatch.Step;continue;}
                healing[i]+=RingMatch.Step*CombatRules.Now.healing;
                int recovered=(int)healing[i];
                if(recovered==0)continue;
                healing[i]-=recovered;
                Injury[i]=(byte)Mathf.Max(0,Injury[i]-recovered);
            }
            if(LastZone>=0 && Injury[LastZone]==0)
            {
                LastZone=-1;
                for(int i=0;i<N;i++)
                    if(Injury[i]>0 && (LastZone<0 || Injury[i]>Injury[LastZone]))LastZone=i;
            }
        }
    }
}
