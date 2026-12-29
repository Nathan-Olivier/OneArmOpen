using UnityEngine;

namespace OneArmOpen
{
    internal sealed partial class RingBody
    {
        const float Dt=RingMatch.Step/2;
        readonly Vector3[] previous=new Vector3[N];
        readonly float[] inverseMass=new float[N], drive=new float[N], drag=new float[N];
        float limp;
        readonly float[] lambda=new float[22], lengths=new float[N];

        // XPBD distance joint. A second chord across a bend prevents folding
        // past the joint stop. Lambda persists for one substep only.
        void Link(int i,int parent,int slot,float length,float softness)
        {
            Vector3 offset=Point[i]-Point[parent];
            float d=offset.magnitude;
            if(d<.00001f)return;
            float alpha=softness/(Dt*Dt);
            float dl=(length-d-alpha*lambda[slot])/(inverseMass[i]+inverseMass[parent]+alpha);
            var correction=offset*(dl/d);
            Point[i]+=correction*inverseMass[i];
            Point[parent]-=correction*inverseMass[parent];
            lambda[slot]+=dl;
        }

        void LimitBend(int i,int parent,int slot,float minimum,float maximum)
        {
            float d2=(Point[i]-Point[parent]).sqrMagnitude;
            if(d2<minimum*minimum || d2>maximum*maximum)
                Link(i,parent,slot,d2<minimum*minimum?minimum:maximum,.000002f);
            else lambda[slot]=0;
        }

        internal void Solve(RingMatch.Fighter p)
        {
            AdvanceStance(p);
            Targets(p);
            bool floor=p.Position.y>-.01f && p.Teeter>=0;
            // Limp from the moment the fighter goes down: weight does the falling, and only the arm still
            // reaches for the floor. The drives return as the fighter gets up.
            bool falling=p.State==Footing.Downed;
            limp=falling?limp+Step:0;
            float posture=falling?Mathf.Lerp(.35f,.035f,limp/.14f):Mathf.Lerp(1,.3f,p.Sprawl);
            float brace=falling?Mathf.Lerp(.3f,posture,(limp-.3f)*4):posture;
            if(falling && limp<.6f) target[8]=target[2]+p.FallDir*.45f+Vector3.down*.35f;
            float flex=Tune.compliance*.000007f;
            for(int i=0;i<N;i++)
            {
                int parent=Parent[i];
                // The single arm telescopes during a committed swing and grip.
                // Other link lengths are mass-centre spans along the driven pose.
                if(parent>=0)lengths[i]=Mathf.Max(.055f,(target[i]-target[parent]).magnitude);
                if(!p.Floored)
                {
                    if(i==0)lengths[i]=.234f;
                    if(i==1)lengths[i]=.181f;
                    if(i==2)lengths[i]=.24f;
                    if(i==3)lengths[i]=.224f;
                    if(i==5)lengths[i]=.263f;
                    if(i==11 || i==14)lengths[i]=Mathf.Clamp(lengths[i],.357f,.424f);
                }
                float strength=(i>=6 && i<=8?brace:posture)*(1-Injury[i]*.004f);
                if(i<=1)strength*=1-p.Loss(Zone.Neck)*.32f;
                float spring=i<=1?Tune.neck:i<=5?Tune.core:i<=8?Tune.arm:Tune.legs;
                if(i==4)spring*=1.52f;
                drive[i]=spring*strength;
                drag[i]=2*Tune.damping*Mathf.Sqrt(drive[i]);
                inverseMass[i]=1/Mass[i];
            }
            // Static friction anchors the supporting foot only, never the hips.
            if(contact[0]>0)inverseMass[11]=0;
            if(contact[1]>0)inverseMass[14]=0;
            for(int sub=0;sub<2;sub++)
            {
                System.Array.Clear(lambda,0,lambda.Length);
                for(int i=0;i<N;i++)
                {
                    previous[i]=Point[i];
                    var accel=(target[i]-Point[i])*drive[i]-speed[i]*drag[i];
                    speed[i]=Vector3.ClampMagnitude(speed[i]+Vector3.ClampMagnitude(accel,640)*Dt,14);
                    if(falling) speed[i]+=Vector3.down*((floor?17.5f:0)*Dt);
                    Point[i]=inverseMass[i]==0?target[i]:Point[i]+speed[i]*Dt;
                }
                for(int pass=0;pass<Tune.iterations;pass++)
                {
                    for(int i=0;i<N;i++)
                    {
                        int b=Parent[i];
                        if(b>=0)Link(i,b,i,lengths[i],i>=6 && i<=8?flex*3:flex);
                    }
                    LimitBend(0,2,15,.345f,.42f);  // head-neck-chest
                    LimitBend(2,4,16,.395f,.472f); // chest-belly-hips
                    LimitBend(8,5,17,.245f,1.91f);
                    LimitBend(8,6,18,.84f*(lengths[7]+lengths[8]),lengths[7]+lengths[8]);
                    LimitBend(11,9,19,.26f,.63f);
                    LimitBend(14,12,20,.26f,.63f);
                    LimitBend(10,13,21,.185f,.87f);
                    if(floor) for(int i=0;i<N;i++)
                        Point[i].y=Mathf.Max(Point[i].y,Radius[i]-p.Position.y);
                }
                for(int i=0;i<N;i++)
                {
                    speed[i]=Vector3.ClampMagnitude((Point[i]-previous[i])/Dt,14);
                    // Whatever lies on the canvas rubs over it.
                    if(falling && floor && Point[i].y<Radius[i]-p.Position.y+.01f) speed[i]*=.86f;
                }
                spin-=Dt*(Rotation*133*(1-.38f*p.Loss(Zone.Neck))+spin*14);
                Rotation=Vector3.ClampMagnitude(Rotation+spin*Dt,36);
            }
        }
    }
}
