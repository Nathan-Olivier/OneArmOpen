using UnityEngine;

namespace OneArmOpen
{
    internal sealed partial class RingBody
    {
        // Foot anchors are world-space points. Only the swing foot follows the
        // predicted landing spot. A slipping foot yields in proportion to grip.
        readonly Vector3[] sole=new Vector3[2];
        readonly float[] contact=new float[2];
        Vector3 takeoff, landing, previousVelocity, travel, catchDir;
        int stepping=-1, nextFoot;
        float phase, duration, lift, shift, time, hipYaw, hipSpeed, chestYaw, chestSpeed;
        float catchTime, squash, wind, extend;
        internal RubberDrives Tune = new RubberDrives();
        internal float Support { get; set; }
        internal bool Catching => catchTime>0;
        // The push of a blow. It takes the upper body along first and the feet after it.
        internal Vector3 Struck;
        const float Step=RingMatch.Step;
        const float SoleHeight=.12f;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x,0,v.z);
        static float Heading(Vector3 v) => Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
        static Vector3 Direction(float yaw) => Quaternion.Euler(0,yaw,0)*Vector3.forward;
        static Vector3 Base(Vector3 pos,Vector3 right,Vector3 front,int leg)
            => Flat(pos)+(leg*2-1)*(right*.203f-front*.068f)+Vector3.up*SoleHeight;

        void StartStance(RingMatch.Fighter p)
        {
            hipYaw=chestYaw=Heading(p.Facing);
            hipSpeed=chestSpeed=time=shift=phase=wind=extend=catchTime=squash=0;
            previousVelocity=travel=catchDir=Struck=Vector3.zero;
            stepping=-1;
            nextFoot=0;
            Support=1;
            for(int i=0;i<2;i++)
            {
                sole[i]=Base(p.Position,Vector3.Cross(Vector3.up,p.Facing),p.Facing,i);
                contact[i]=1;
            }
        }

        static void Turn(ref float yaw,ref float rate,float goal,float spring,float damping)
        {
            // The drive follows the short arc, including across the +/-180 seam.
            float torque=Mathf.DeltaAngle(yaw,goal)*spring-2*damping*Mathf.Sqrt(spring)*rate;
            rate=Mathf.Clamp(rate+torque*Step,-720,720);
            yaw=Mathf.DeltaAngle(0,yaw+rate*Step);
        }

        void AdvanceStance(RingMatch.Fighter p)
        {
            time+=Step;
            var v=Flat(p.Velocity);
            float pace=v.magnitude;
            float run=Mathf.Clamp01(pace/4);
            var change=p.Velocity-previousVelocity;
            var kick=Flat(change);
            float load=Mathf.Max(kick.magnitude,p.TiltRate.magnitude*.74f);
            catchTime=Mathf.Max(0,catchTime-Step);
            if(catchTime<=0 && !p.Floored && (load>1.58f || p.Tilt.magnitude>Tune.catchThreshold))
            {
                catchTime=.39f;
                catchDir=(p.Tilt+p.TiltRate*.085f+kick*.055f).normalized;
                if(stepping<0)nextFoot=Vector3.Dot(catchDir,Direction(hipYaw+90))>0 ? 1:0;
            }
            // Coordinates are relative to the moving base. Changes in momentum
            // must still act on the mass above the feet, including rope rebounds.
            var inertia=Vector3.ClampMagnitude(change-Struck*CombatRules.Now.upperBody,5)*Tune.inertia;
            Struck=Vector3.zero;
            for(int i=0;i<=8;i++)
            {
                float exposure=i<=1?.68f:i>=6?.77f:i==4?.12f:.36f;
                speed[i]-=inertia*exposure;
            }
            if(p.Grounded && previousVelocity.y<-.8f)
                squash=Mathf.Min(.11f,-previousVelocity.y*.029f);
            squash=Mathf.MoveTowards(squash,0,Step*.48f);
            previousVelocity=p.Velocity;
            travel=Vector3.Lerp(travel,v,.29f);
            motion=new PunchMotion(p.Kind,p.Swing,p.Charge,p.Recoil);
            wind=motion.Wind;
            extend=motion.Reach;
            float twist=Tune.punchTwist*motion.Twist;
            float aim=Heading(p.Facing);
            float loadSide=stepping==0?1:stepping==1?-1:0;
            float targetShift=loadSide*Mathf.Sin(phase*Mathf.PI)*Mathf.Max(.32f,run);
            shift=Mathf.Lerp(shift,targetShift,.33f);
            Turn(ref hipYaw,ref hipSpeed,aim+7*shift+twist*.28f,Tune.hipSpring,.79f);
            Turn(ref chestYaw,ref chestSpeed,aim-9*shift+twist,Tune.torsoSpring,.69f);
            var front=Direction(hipYaw);
            var right=Vector3.Cross(Vector3.up,front);
            if(!p.Grounded || p.Floored)
            {
                stepping=-1;
                phase=0;
                Support=.5f;
                for(int i=0;i<2;i++)
                {
                    contact[i]=0;
                    var loose=Base(p.Position,right,front,i)+Vector3.up*(p.Position.y+.07f)
                        +front*((i*2-1)*.17f)-v*.048f;
                    sole[i]=Vector3.Lerp(sole[i],loose,.37f);
                }
                return;
            }
            var stance0=Base(p.Position,right,front,0);
            var stance1=Base(p.Position,right,front,1);
            float d0=Flat(sole[0]-stance0).magnitude,d1=Flat(sole[1]-stance1).magnitude;
            bool catchStep=catchTime>.19f;
            bool moving=pace>.43f;
            bool pivot=Mathf.Max(d0,d1)>.145f;
            if(stepping<0 && (moving || pivot || catchStep))
            {
                stepping=!moving && !catchStep ? (d0>d1?0:1) : nextFoot;
                nextFoot=1-stepping;
                takeoff=landing=sole[stepping];
                phase=0;
                duration=catchStep?.12f:Mathf.Lerp(.265f,Tune.runningStep,run);
                lift=Tune.stepLift*(catchStep?1.2f:Mathf.Lerp(.44f,1,run));
            }

            // A capture step aims beyond the body's velocity and off-centre mass.
            var correction=Vector3.ClampMagnitude(Flat(Point[2]-Point[4])*.33f+p.TiltRate*.065f,.14f);
            for(int leg=0;leg<2;leg++)
            {
                var stance=leg==0?stance0:stance1;
                if(leg==stepping)
                {
                    phase=Mathf.Min(1,phase+Step/duration);
                    var reach=v*(duration*.52f)+correction+catchDir*(catchTime*.39f);
                    var dest=stance+Vector3.ClampMagnitude(reach,Mathf.Lerp(.385f,.52f,(pace-4)/3));
                    // Do not cross the planted boot on a lateral recovery step.
                    var outward=right*(leg*2-1);
                    float gap=Vector3.Dot(dest-sole[1-leg],outward);
                    if(gap<.195f && Mathf.Abs(hipSpeed)<160)
                        dest+=outward*Mathf.Min(.22f,.195f-gap);
                    landing=Vector3.Lerp(landing,dest,.67f);
                    sole[leg]=Vector3.Lerp(takeoff,landing,Mathf.SmoothStep(0,1,phase))
                             +Vector3.up*(lift*Mathf.Sin(Mathf.PI*phase));
                    contact[leg]=phase>=1?1:0;
                }
                else
                {
                    float damage=p.Loss(leg==0?Zone.LFoot:Zone.RFoot);
                    float slip=Mathf.Clamp01(1-p.SurfaceGrip+.26f*damage);
                    sole[leg]+=v*(Step*slip);
                    sole[leg].y=SoleHeight;
                    contact[leg]=1;
                }
                // Release an overextended anchor after a teleport or violent shove.
                sole[leg]=stance+Vector3.ClampMagnitude(sole[leg]-stance,Mathf.Lerp(.515f,.6f,(pace-4)/3));
            }
            if(stepping>=0)
            {
                p.Stride=Mathf.Repeat(stepping+phase,2);
                if(phase>=1)stepping=-1;
            }
            else p.Stride=Mathf.Repeat(Mathf.Round(p.Stride),2);
            float pressure=0;
            for(int i=0;i<2;i++)
            {
                float loss=p.Loss(i==0?Zone.LShin:Zone.RShin)+p.Loss(i==0?Zone.LFoot:Zone.RFoot);
                pressure+=contact[i]*(1-.19f*loss);
            }
            Support=Mathf.Clamp(.60f+.22f*pressure-(Catching?.105f:0),.49f,1);
        }
    }
}
