using UnityEngine;

namespace OneArmOpen
{
    internal enum Zone { Head, Neck, Chest, Belly, Hips, Shoulder, Upper, Forearm, Hand,
        LThigh, LShin, LFoot, RThigh, RShin, RFoot, Count }

    // Host-side position based dynamics. Positions are world-oriented offsets from
    // the moving foot support. Each link has inertia, a pose drive and a distance limit.
    internal sealed partial class RingBody
    {
        internal const int N=(int)Zone.Count;
        internal static readonly string[] Labels={"Head","Neck","Chest","Abdomen","Pelvis","Shoulder","Upper arm",
            "Forearm","Glove","Left thigh","Left shin","Left foot","Right thigh","Right shin","Right foot"};
        static readonly int[] Parent={1,2,3,4,-1,2,5,6,7,4,9,10,4,12,13};
        static readonly float[] Mass={4.6f,1,10,6,9,2,2.2f,1.9f,2.1f,5,3,2,5,3,2};
        internal const float HeadScale=1.075f;
        static readonly float[] Radius={.31f*HeadScale,.09f,.225f,.18f,.18f,.12f,.115f,.11f,.17f,.14f,.12f,.105f,.14f,.12f,.105f};
        internal readonly Vector3[] Point=new Vector3[N];
        readonly Vector3[] target=new Vector3[N], speed=new Vector3[N];
        internal readonly byte[] Injury=new byte[N];
        internal Vector3 Rotation;
        Vector3 spin;
        internal int LastZone=-1;
        internal Vector3 PointAt(Zone z)=>Point[(int)z];

        void Targets(RingMatch.Fighter p)
        {
            Vector3 up=Vector3.up;
            Vector3 front=Direction(hipYaw),right=Vector3.Cross(up,front);
            Vector3 torso=Direction(chestYaw),across=Vector3.Cross(up,torso);
            float run=Mathf.Clamp01(travel.magnitude*.25f);
            float catchWave=Mathf.Sin(catchTime*(Mathf.PI/.39f));
            float gait=Mathf.Sin(phase*Mathf.PI)*run;
            float brace=.045f*(p.Loss(Zone.LThigh)+p.Loss(Zone.RThigh))+.12f*p.Loss(Zone.Hips);
            float breathe=Mathf.Sin(time*3.3f);
            var sway=right*(Tune.weightShift*shift+.012f*breathe);
            var legDrive=travel*.018f+catchDir*(catchWave*.064f);
            var load=torso*(motion.Lean*.11f-wind*.068f)+across*(wind*.067f-extend*.058f);
            target[4]=up*(.73f-brace+.064f*gait-.083f*catchWave-motion.Dip-squash)+sway+load*.36f;
            var bend=p.Tilt*.79f+legDrive+load+across*(.027f*breathe-.044f*shift)
                +torso*(.026f+.085f*p.Loss(Zone.Belly));
            if(p.Teeter>0) bend+=across*(.102f*Mathf.Sin(time*14));
            // Dazed: the upper body rolls around over busy feet.
            bool dazed=p.State==Footing.Staggered;
            if(dazed) bend+=across*(.12f*Mathf.Sin(time*8.5f))+torso*(.07f*Mathf.Sin(time*6.1f));
            // Leaning into a sprint and into a quick step.
            if(p.Sprinting) bend+=torso*.1f;
            if(p.Dash>0) bend+=Flat(p.Velocity)*.022f;
            var spine=(up*.458f+bend).normalized;
            target[3]=target[4]+spine*.224f;
            target[2]=target[3]+spine*(.24f+.009f*breathe);
            target[1]=target[2]+spine*.181f;
            target[0]=target[1]+(up+spine*.71f+across*(.14f*Mathf.Sin(time*2.4f))).normalized*.234f;
            target[5]=target[2]+across*.263f+up*(.047f*extend-.026f*shift);

            // Commit gameplay aim at swing start. Follow it with a driven arm.
            var aim=Quaternion.LookRotation(p.Swing>0?p.StrikeDir:p.Facing)*Quaternion.Euler(p.Swing>0?p.StrikePitch:p.Pitch,0,0);
            var local=motion.Glove(p.ArmLoss,p.Radius,false);
            Vector3 hand=target[0]+aim*local;
            if(p.Guard)hand=target[0]+aim*new Vector3(.173f,-.155f,.57f);
            if(p.Swing<=0 && p.Charge<=0 && !p.Guard)
            {
                // The arm swings along with the run, and flails for balance after a heavy blow.
                float swing=Mathf.InverseLerp(3.5f,7,travel.magnitude);
                hand+=torso*(Mathf.Sin(p.Stride*Mathf.PI)*.2f*swing-.12f*swing)-up*(.13f*swing);
                if(dazed || p.Teeter>0) hand=target[5]+across*(.42f+.12f*Mathf.Sin(time*11))
                    +up*(.12f+.34f*Mathf.Cos(time*11))+torso*(.3f*Mathf.Sin(time*11));
            }
            if(p.Grip!=0)hand=target[5]+Vector3.ClampMagnitude(p.GrabPoint-p.Position-target[5],1.48f);
            target[8]=hand;
            target[6]=(target[5]+hand)*.5f+(across*.18f-up*.235f)*(1-.74f*extend);
            target[7]=(target[6]+hand)*.5f;
            for(int leg=0;leg<2;leg++)
            {
                int j=9+leg*3;
                float sign=leg*2-1;
                var socket=target[4]+right*(.163f*sign);
                var boot=sole[leg]-p.Position;
                var span=boot-socket;
                var outward=Vector3.ProjectOnPlane(front+right*(sign*.18f),span).normalized;
                float knee=Mathf.Sqrt(Mathf.Max(.0025f,.384f*.384f-span.sqrMagnitude*.25f));
                target[j+2]=boot;
                target[j+1]=(socket+boot)*.5f+outward*(knee+.066f*p.Loss((Zone)(j+1)));
                target[j]=(socket+target[j+1])*.5f;
            }
            if(p.Sprawl>0)
            {
                float fall=p.Sprawl;
                bool rising=p.State==Footing.Recovering;
                var axis=Vector3.Cross(up,p.FallDir);
                var turn=Quaternion.AngleAxis(fall*78,axis);
                // On the way up the feet get under the body first, and the head comes last.
                var legs=rising?Quaternion.AngleAxis(fall*fall*78,axis):turn;
                var hip=target[4];
                for(int j=0;j<N;j++)
                {
                    var v=(j>=9?legs:turn)*(target[j]-hip)+hip-up*fall*.46f;
                    if(rising && j<9 && j!=4) v+=torso*(.3f*Mathf.Sin(fall*Mathf.PI)*Mathf.Clamp01(target[j].y-hip.y+.1f));
                    v.y=Mathf.Max(v.y,Radius[j]);
                    target[j]=v;
                }
            }
        }

        internal void Reset(RingMatch.Fighter p)
        {
            motion=default;
            limp=0;
            System.Array.Clear(healing,0,N);
            System.Array.Clear(relax,0,N);
            System.Array.Clear(Injury,0,N);
            System.Array.Clear(speed,0,N);
            LastZone=-1;
            spin=Rotation=Vector3.zero;
            StartStance(p);
            Targets(p);
            System.Array.Copy(target,Point,N);
        }

        // Use the driven head and actual mass centres, independent of local camera
        // settings. Existing reach, timing, guard and scoring stay in RingMatch.
        internal int Contact(RingMatch.Fighter a,RingMatch.Fighter b) => Gap(a,b,out int pick)>Touch ? -1 : pick;

        // A glove this close to a body part hits it.
        internal const float Touch=.61f;
        internal float Gap(RingMatch.Fighter a,RingMatch.Fighter b,out int pick)
        {
            var ray=Quaternion.LookRotation(a.StrikeDir)*Quaternion.Euler(a.StrikePitch,0,0)*Vector3.forward;
            var origin=a.Position-b.Position+a.Body.PointAt(Zone.Head);
            float best=float.MaxValue;
            pick=0;
            for(int i=0;i<N;i++)
            {
                var v=Point[i]-origin;
                // Ignore the idle glove alongside the shooter's head when aiming past it.
                float depth=Vector3.Dot(v,ray);
                if(depth<.16f)continue;
                float along=Mathf.Min(depth,a.Radius+.45f);
                float gap=(v-ray*along).magnitude-Radius[i]*.48f;
                if(gap<best){best=gap;pick=i;}
            }
            return best;
        }

        // Where the punch meets the surface of a body part, measured from its centre.
        internal Vector3 Spot(RingMatch.Fighter a,RingMatch.Fighter b,int part)
        {
            var ray=Quaternion.LookRotation(a.StrikeDir)*Quaternion.Euler(a.StrikePitch,0,0)*Vector3.forward;
            var v=Point[part]-(a.Position-b.Position+a.Body.PointAt(Zone.Head));
            float size=Radius[part], along=Mathf.Max(0,Vector3.Dot(v,ray));
            var beside=Vector3.ClampMagnitude(ray*along-v,size);
            return beside-ray*Mathf.Sqrt(Mathf.Max(0,size*size-beside.sqrMagnitude));
        }

        internal void Hit(RingMatch.Fighter p,int i,Vector3 dir,int damage,float force)
        {
            LastZone=i;
            var tune=CombatRules.Now;
            void Bruise(int part,float scale)
            {
                if(part<0)return;
                int amount=Mathf.Max(1,Mathf.RoundToInt(damage*scale));
                Injury[part]=(byte)Mathf.Min(tune.worstInjury,Injury[part]+amount);
                relax[part]=tune.healDelay;
                healing[part]=0;
            }
            Bruise(i,tune.injury);
            Bruise(Parent[i],tune.injuryBeside);
            speed[i]+=dir*Mathf.Min(10,force*6/Mass[i]);
            if(i<=1)
            {
                spin+=Vector3.Cross(Vector3.up,dir)*force*142;
                p.TiltRate+=dir*.32f;
            }
            if(i>=2 && i<=4)p.TiltRate+=dir*.52f;
            if(i>=5 && i<=8)speed[(int)Zone.Shoulder]+=dir*force*.45f;
            if(i>=9)p.TiltRate+=dir*.69f;
        }
    }

    internal sealed partial class RingMatch
    {
        internal sealed partial class Fighter
        {
            internal readonly RingBody Body=new();
            internal Vector3 GrabPoint, FallDir, LastFacing;
            internal float StrikePitch, Buffer, Down, DownDuration, Immune, TurnRate, Momentum, SwingSpeed, Spin;
            internal float SurfaceGrip=1;
            // Where a rival's glove closes: the chest of a limp body, the collar otherwise.
            internal Vector3 HoldPoint => Position+(Floored?Body.PointAt(Zone.Chest):Vector3.up*1.14f);
            internal float Loss(Zone z)=>Body.Injury[(int)z]*.01f;
            internal float ArmLoss=>Mathf.Max(Mathf.Max(Loss(Zone.Shoulder),Loss(Zone.Hand)*.65f),Mathf.Max(Loss(Zone.Upper),Loss(Zone.Forearm)));
            internal float LegLoss=>Mathf.Max(Mathf.Max(Loss(Zone.LShin),Loss(Zone.RShin)),Mathf.Max(Loss(Zone.LThigh),Loss(Zone.RThigh)));
            internal void ResetBody()
            {
                ClearCombat();
                ResetCards();
                ClearKnockdown();
                Buffer=TurnRate=StrikePitch=Momentum=Spin=0;
                SurfaceGrip=SwingSpeed=1;
                Slide=Dash=DashWait=RamRest=0;
                Launched=false;
                SprintHeld=Sprinting=false;
                LastFacing=Facing;
                GrabPoint=Vector3.zero;
                FallDir=-Facing;
                Body.Reset(this);
            }
        }
    }
}
