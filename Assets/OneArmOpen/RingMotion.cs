using UnityEngine;

namespace OneArmOpen
{
    // A little life on top of the physics: breathing, blinking, squash and stretch, loose hair.
    // It runs after the pose, on this screen only. The fight never reads it, and it never moves
    // a joint while a round is being fought, so what you see stays what you can hit.
    public sealed partial class RingGame
    {
        // One value that swings back to zero.
        struct Spring
        {
            internal float Value, Speed;
            internal void Step(float dt,float stiffness,float damping)
            {
                // Small steps, so that a slow frame cannot make it explode.
                for(float left=Mathf.Min(dt,.05f);left>0;left-=.008f)
                {
                    float t=Mathf.Min(left,.008f);
                    Speed-=(Value*stiffness+Speed*damping)*t;
                    Value+=Speed*t;
                }
                Value=Mathf.Clamp(Value,-1,1);
            }
        }

        static Vector3 Squash(float amount) => new Vector3(1-amount*.5f,1+amount,1-amount*.5f);

        void Liven(int i,Puppet p,RingMatch.Fighter f,bool fresh,bool lobby,float dt)
        {
            float time=Time.unscaledTime+i*1.7f;
            if(fresh)
            {
                p.BodySquash=p.HeadSquash=p.GloveSquash=p.SwayX=p.SwayZ=default;
                p.LastHead=p.Joints[Head];
                p.LastGlove=p.Joints[Hand]-p.Joints[Chest];
                p.Flat=false;
            }
            if(!lobby) Kickup(i,p,f);
            p.BodySquash.Step(dt,340,13);
            p.HeadSquash.Step(dt,300,11);
            p.GloveSquash.Step(dt,420,17);
            float lively=Calm?.35f:1;
            float breath=p.Fallen?0:Mathf.Sin(time*(lobby?2.6f:3.4f))*.016f;
            p.Body.localScale=Squash(p.BodySquash.Value*.16f*lively+breath);
            p.Face.localScale=Squash(p.HeadSquash.Value*.17f*lively+breath*.35f)*RingBody.HeadScale;

            // The glove stretches along its path and flattens when it lands.
            var glove=p.Joints[Hand]-p.Joints[Chest];
            float speed=dt>0?(glove-p.LastGlove).magnitude/dt:0;
            p.LastGlove=glove;
            p.GloveStretch=Mathf.Lerp(p.GloveStretch,Mathf.InverseLerp(3,13,speed),1-Mathf.Exp(-30*dt));
            float along=(p.GloveStretch*.13f+p.GloveSquash.Value*.24f)*lively;
            p.Glove.localScale=new Vector3(1-along*.5f,1-along*.5f,1+along);

            if(p.Dangle)
            {
                var move=dt>0?(p.Joints[Head]-p.LastHead)/dt:Vector3.zero;
                p.LastHead=p.Joints[Head];
                var change=Quaternion.Inverse(p.Face.rotation)*Vector3.ClampMagnitude(move-p.HeadMove,6);
                p.HeadMove=move;
                p.SwayX.Speed+=change.z*1.5f;
                p.SwayZ.Speed-=change.x*1.5f;
                p.SwayX.Step(dt,190,6);
                p.SwayZ.Step(dt,190,6);
                p.Dangle.localRotation=Quaternion.Euler(p.SwayX.Value*24*lively,0,p.SwayZ.Value*24*lively);
            }
        }

        // Small clouds of dust: running feet, a body hitting the floor, a heavy hit. A fixed number of balls, reused.
        struct Puff { internal Vector3 At, Move; internal float Born, Life, Size; }
        readonly Puff[] puffs=new Puff[14];
        readonly Transform[] puffBalls=new Transform[14];
        int nextPuff;

        void BuildPuffs(Material white)
        {
            for(int k=0;k<puffBalls.Length;k++)
            {
                var ball=puffBalls[k]=Solid("Puff",PrimitiveType.Sphere,Vector3.zero,Vector3.one,white,transform);
                ball.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                ball.gameObject.SetActive(false);
            }
        }

        void Dust(Vector3 at,int count,float size,float speed)
        {
            if(Calm) count=(count+1)/2;
            for(int n=0;n<count;n++)
            {
                float a=nextPuff*2.4f;
                puffs[nextPuff]=new Puff { At=at, Move=new Vector3(Mathf.Cos(a),.55f+.25f*(n%3),Mathf.Sin(a))*speed,
                    Born=Time.time, Life=.34f+.05f*(n%4), Size=size*(.75f+.25f*(n%3)) };
                nextPuff=(nextPuff+1)%puffs.Length;
            }
        }

        void PuffFrame()
        {
            for(int k=0;k<puffs.Length;k++)
            {
                ref var p=ref puffs[k];
                float t=p.Life<=0?1:(Time.time-p.Born)/p.Life;
                bool on=t<1;
                if(puffBalls[k].gameObject.activeSelf!=on) puffBalls[k].gameObject.SetActive(on);
                if(!on) continue;
                float slow=1-(1-t)*(1-t);
                puffBalls[k].position=p.At+p.Move*(slow*p.Life);
                puffBalls[k].localScale=Vector3.one*(p.Size*(.5f+slow*.9f)*(1-t*t));
            }
        }

        // Feet that push off hard and bodies that land raise dust. Read from the pose, never the other way round.
        void Kickup(int i,Puppet p,RingMatch.Fighter f)
        {
            int step=Mathf.Min(1,Mathf.FloorToInt(p.Stride));
            float pace=new Vector2(f.Velocity.x,f.Velocity.z).magnitude;
            if(step!=p.DustFoot && pace>5.7f && f.State==Footing.Standing && shown[i].y<.05f && phase==RingMatch.Stage.Fighting)
                Dust(new Vector3(p.Joints[step==0?BootL:BootR].x,.06f,p.Joints[step==0?BootL:BootR].z),2,.13f,.7f);
            p.DustFoot=step;
            if(f.Dash>0 && !p.Dashing && shown[i].y<.05f) Dust(new Vector3(shown[i].x,.06f,shown[i].z),4,.17f,1.3f);
            p.Dashing=f.Dash>0;
            bool flat=(p.Fallen || f.State==Footing.Downed) && p.Joints[Hip].y<.42f && shown[i].y>-.1f;
            if(flat && !p.Flat) Dust(new Vector3(p.Joints[Hip].x,.08f,p.Joints[Hip].z),7,.24f,1.9f);
            p.Flat=flat;
        }

        // The lobby: a bounce, and a jab at the air now and then.
        static Vector3 ShadowBox(int i)
        {
            float t=Mathf.Repeat(Time.time+i*2.9f,6.1f);
            float first=Mathf.Clamp01(1-Mathf.Abs(t-.2f)/.17f), second=Mathf.Clamp01(1-Mathf.Abs(t-.62f)/.2f);
            float reach=Mathf.SmoothStep(0,1,Mathf.Max(first,second));
            return new Vector3(-.2f,.17f,.42f)*reach;
        }

        // Between rounds the winner hops with the glove in the air. Nobody can be hit then.
        void Celebrate(int i,Puppet p,bool dead,bool isMine,float dt)
        {
            bool won=(phase==RingMatch.Stage.RoundOver || phase==RingMatch.Stage.MatchOver) && winner==i && !dead && !isMine;
            // On the way into the ring both greet with the glove up.
            bool greet=Opening && !Cut && !isMine && introClock<2.5f && introClock>1.15f;
            p.Joy=Mathf.MoveTowards(p.Joy,won || greet?1:0,dt*4);
            if(p.Joy<=0 || p.Fallen) return;
            float beat=Mathf.Abs(Mathf.Sin(Time.unscaledTime*6.2f))*.2f*p.Joy;
            for(int n=0;n<p.Joints.Length;n++) p.Joints[n].y+=beat*(n>=KneeL?.8f:1);
            var up=p.Joints[Head]+p.Turn*new Vector3(.34f,.5f+Mathf.Sin(Time.unscaledTime*12.4f)*.05f,.1f);
            p.Joints[Hand]=Vector3.Lerp(p.Joints[Hand],up,p.Joy);
            p.Joints[Elbow]=Vector3.Lerp(p.Joints[Elbow],Bend(p.Joints[Chest]+p.Shoulder,p.Joints[Hand],p.Turn*Vector3.right,.424f),p.Joy);
        }
    }
}
