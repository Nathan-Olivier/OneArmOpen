using UnityEngine;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        // Positions in world space. The same joints drive planted steps and the
        // loose, position-constrained ragdoll after a knockout.
        const int Hip=0, Chest=1, Head=2, Elbow=3, Hand=4, KneeL=5, BootL=6, KneeR=7, BootR=8;
        sealed class Puppet
        {
            internal readonly Vector3[] Joints = new Vector3[9], Last = new Vector3[9];
            internal Vector3 Shoulder, PelvisAxis, ViewGlove;
            internal readonly Quaternion[] BootTurn=new Quaternion[2];
            internal readonly Transform[] Legs = new Transform[4], Boots = new Transform[2];
            internal Transform Body, Shorts, Face, Upper, Forearm, Glove, Line, Shadow;
            internal GameObject Rig;
            internal int Skin;
            internal Quaternion Turn;
            internal Vector3 Lean;
            internal float Stride, Shock, Rest;
            internal bool Fallen;
            // The step before the last one, and the place in between that is drawn.
            internal readonly Vector3[] Before=new Vector3[9], Drawn=new Vector3[9];
            internal Footing LastState;
            internal int LastSwingId, LastHit, LastTotal, LastGrip, MovingFoot = -1;
            internal float SmoothSwing, GuardBlend, SwingPace;
            internal PunchKind SwingKind;
            internal readonly Vector3[] Filtered=new Vector3[9];
            // Calm, hurt, knocked out and blinking. Only for show, like all of the rest here: never read by the fight.
            internal readonly GameObject[] Looks=new GameObject[4];
            internal Transform Dangle;
            internal Spring BodySquash, HeadSquash, GloveSquash, SwayX, SwayZ;
            internal Vector3 LastHead, HeadMove, LastGlove;
            internal float Ouch, GloveStretch, Joy;
            internal bool Wet, Flat;
            internal int DustFoot;
            // Hit stop: the struck body hangs still for a moment and trembles. Only the picture waits, never the fight.
            internal float Freeze, FreezeLength;
            internal Vector3 FreezeAt;
            internal bool Dashing;
        }

        static readonly string[] SkinNames = { "BLUE", "RED", "RAPPER", "ALIEN" };
        static readonly string[] SkinModels = { "SkinBlueFighter", "SkinRedFighter", "SkinRapperFighter", "SkinAlienFighter" };
        static readonly string[] LookNames = { "FaceCalm", "FaceHurt", "FaceOut", "FaceBlink" };
        static readonly Color[] SkinAccents = { new Color32(104, 178, 255, 255), new Color32(255, 124, 104, 255),
            new Color32(236, 224, 196, 255), new Color32(150, 232, 112, 255) };
        Material handleMat, shadowMat;

        Puppet MakeBoxer(int i, int skin)
        {
            var model = Resources.Load<GameObject>(SkinModels[skin]);
            if (model == null) model = Resources.Load<GameObject>(SkinModels[0]);
            var rig = Instantiate(model, transform, false).transform;
            var p = new Puppet
            {
                Rig = rig.gameObject,
                Skin = skin,
                Body = rig.Find("Body"), Shorts = rig.Find("Shorts"), Face = rig.Find("Head"),
                Upper = rig.Find("Upper"), Forearm = rig.Find("Forearm"), Glove = rig.Find("Glove")
            };
            for (int k = 0; k < 2; k++)
            {
                string side = k == 0 ? "L" : "R";
                p.Legs[k * 2] = rig.Find("Thigh" + side);
                p.Legs[k * 2 + 1] = rig.Find("Shin" + side);
                p.Boots[k] = rig.Find("Boot" + side);
            }
            for (int k = 0; k < p.Looks.Length; k++) p.Looks[k] = p.Face.Find(LookNames[k])?.gameObject;
            p.Dangle = p.Face.Find("Dangle");
            // One set of models for both corners. The corner only decides the palette.
            if (i == 1 && p.Looks[0])
            {
                var corner = Resources.Load<Material>("FighterCoral");
                foreach (var part in rig.GetComponentsInChildren<MeshRenderer>(true)) part.sharedMaterial = corner;
            }
            p.Line = Solid("Grip", PrimitiveType.Cube, Vector3.zero, Vector3.one, handleMat, rig);
            p.Shadow = Solid("Contact", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.61f, .002f, .41f), shadowMat, rig);
            return p;
        }

        bool EnsureSkin(int i, int desiredSkin)
        {
            if (puppets[i] != null && puppets[i].Skin == desiredSkin && puppets[i].Rig != null)
                return false;
            if (puppets[i] != null && puppets[i].Rig != null)
                Destroy(puppets[i].Rig);
            puppets[i] = MakeBoxer(i, desiredSkin);
            return true;
        }

        static void Limb(Transform t,Vector3 top,Vector3 end,Quaternion body)
        {
            var axis=top-end;
            Quaternion turn=Quaternion.FromToRotation(body*Vector3.up,axis.normalized);
            t.SetPositionAndRotation((top+end)*.5f,turn*body);
            t.localScale=new Vector3(1,axis.magnitude/.4f,1);
        }

        static Vector3 Bend(Vector3 a,Vector3 b,Vector3 pole,float length)
        {
            var dir=b-a;
            var outward=Vector3.ProjectOnPlane(pole,dir).normalized;
            return (a+b)*.5f + outward*Mathf.Sqrt(Mathf.Max(.003f,length*length-dir.sqrMagnitude*.25f));
        }

        int SwingId(RingMatch.Fighter f,bool isMine) => (ushort)(isMine && !hosting?f.Click:f.AttackId);
        bool Unanswered(int click)
        {
            foreach(var a in pending) if((ushort)a.Id==click) return true;
            return view[1].Buffer>0 && view[1].BufferClick==click;
        }

        void Pose(int i,bool fresh,bool isMine,float dt)
        {
            var p=puppets[i];
            var f=view[i];
            var pos=shown[i];
            var j=p.Joints;
            bool lobby=phase==RingMatch.Stage.Waiting;
            var look=lobby ? Quaternion.Euler(0,i==0 ? 149:-149,0) :
                isMine && InRing ? Quaternion.Euler(0,yaw,0) : Quaternion.LookRotation(f.Facing);
            float turnSpeed = isMine ? 28 : 18;
            if(fresh)
            {
                p.Fallen=false;
                p.Turn=look;
                p.Shock=p.Ouch=0;
                p.Lean=Vector3.zero;
                p.LastSwingId=SwingId(f,isMine);
                p.LastHit=f.HitCount; p.LastTotal=f.HitTotal; p.LastState=f.State; p.LastGrip=f.Grip;
                p.Stride=f.Stride; p.MovingFoot=-1;
                p.Rest=0;
                p.SmoothSwing=p.GuardBlend=0;
                if(isMine)previewStart=-10;
            }
            // In the lobby the host's fighters can still carry the last match.
            int hits=lobby?0:f.HitCount-p.LastHit&255;
            if(fresh) p.Freeze=0;
            if(hits>0) ShowHit(i,f,hits,f.HitTotal-p.LastTotal&255);
            if(p.Freeze>0)
            {
                p.Freeze-=dt;
                // Your own view and place never wait.
                if(!isMine)
                {
                    float left=Mathf.Clamp01(p.Freeze/p.FreezeLength);
                    pos=Vector3.Lerp(pos,p.FreezeAt,Mathf.Min(1,left*3));
                    pos+=new Vector3(Mathf.Sin(Time.unscaledTime*170),0,Mathf.Cos(Time.unscaledTime*147))*(.028f*Mathf.Min(1,shake*.5f)*left);
                }
            }
            if(!lobby) ShowState(i,p.LastState,f.State);
            p.LastHit=f.HitCount;
            p.LastTotal=f.HitTotal;
            p.LastState=f.State;
            // The guest's own swing runs from the look-ahead, so the glove leaves with the click.
            // It is known by the number of that click, so it plays once however late the host's
            // answer comes, and a refused click never hides the next one.
            var hand=isMine?Mine:f;
            int swingId=SwingId(hand,isMine);
            bool started=(short)(swingId-p.LastSwingId)>0;
            // Look-ahead stopped, for example in a grab, before the host answered this click.
            bool unanswered=isMine && hand==f && (short)(swingId-p.LastSwingId)<0 && Unanswered(p.LastSwingId);
            bool confirming=started && isMine && previewKind==hand.Kind && Time.unscaledTime-previewStart<PreviewHold;
            if(started)
            {
                p.LastSwingId=swingId;
                p.SwingKind=hand.Kind;
                p.SwingPace=hand.SwingSpeed;
                if(isMine)previewStart=-10;
                PlayEffect(0,hand.Kind==PunchKind.Jab?.68f:1);
            }
            if(f.Grip!=0 && p.LastGrip==0) PlayEffect(2);
            p.LastGrip=f.Grip;
            p.Shock=Mathf.MoveTowards(p.Shock,0,dt*3.9f);
            // Run the glove at display rate between host snapshots. Anticipate the
            // local windup only. An unconfirmed swing cannot generate a hit.
            float since=hand==f?Time.unscaledTime-lastStateTime:Time.time-lastFixedTime;
            float predicted=Mathf.Max(0,hand.Swing-Mathf.Clamp(since,0,.05f)*hand.SwingSpeed);
            var visualKind=hand.Kind;
            bool anticipate=isMine && hand.Swing<=0 && Time.unscaledTime-previewStart<PreviewHold;
            if(anticipate)
            {
                visualKind=previewKind;
                var spec=PunchSpec.For(visualKind);
                predicted=RingMatch.SwingLength*(1-Mathf.Min(spec.Start*.50f,Time.unscaledTime-previewStart)/spec.Duration);
            }
            float advance=Mathf.Max(0,p.SmoothSwing-dt*(unanswered?p.SwingPace:hand.SwingSpeed));
            // The glove sticks to what it hit for the same moment.
            if(isMine && puppets[1-i]!=null && puppets[1-i].Freeze>0 && !started && !anticipate) predicted=Mathf.Max(predicted,p.SmoothSwing-dt*.6f);
            if(unanswered)
            {
                visualKind=p.SwingKind;
                anticipate=false;
                predicted=advance;
            }
            // The host shows this swing later than this screen did. Finish it instead of waiting.
            else if(!started && !anticipate && !fresh && predicted>p.SmoothSwing+.1f) predicted=advance;
            // Never wind the glove backwards when a delayed confirmation
            // arrives. Only a new swing may reset normalized time.
            if(confirming && p.SmoothSwing>0) p.SmoothSwing=Mathf.Min(predicted,p.SmoothSwing);
            else if(started || anticipate || fresh) p.SmoothSwing=predicted;
            else
            {
                p.SmoothSwing=Mathf.Min(p.SmoothSwing,Mathf.Lerp(advance,predicted,1-Mathf.Exp(-22*dt)));
                if(predicted==0 && p.SmoothSwing>.47f) p.SmoothSwing=0;
            }
            var motion=new PunchMotion(visualKind,p.SmoothSwing,anticipate?0:hand.Charge,f.Recoil);
            float wind=motion.Wind, swing=motion.Reach;
            p.GuardBlend=Mathf.MoveTowards(p.GuardBlend,hand.Guard?1:0,dt*9);
            if(f.Stride>1.99999f) p.Stride=0;
            bool dead=f.HP<=0;
            if(!p.Fallen)
            {
                p.Turn=Quaternion.Slerp(p.Turn,look,1-Mathf.Exp(-turnSpeed*dt));
                Vector3 forward=p.Turn*Vector3.forward, side=p.Turn*Vector3.right;
                float diff=Mathf.DeltaAngle(p.Stride*180,f.Stride*180)/180;
                p.Stride=Mathf.Repeat(p.Stride+diff*(1-Mathf.Exp(-34*dt)),2);
                if(lobby)
                {
                    j[Hip]=pos+Vector3.up*(.728f+(Calm?.012f:.026f)*Mathf.Sin(Time.time*5.2f+i));
                    j[Chest]=j[Hip]+Vector3.up*.465f;
                    j[Head]=j[Chest]+Vector3.up*.399f+side*(Mathf.Sin(Time.time*3.5f+i)*.013f);
                    for(int k=0;k<2;k++)
                    {
                        float sign=k*2-1;
                        int foot=k==0?BootL:BootR;
                        j[foot]=pos+side*(sign*.202f)+forward*(-sign*.073f)+Vector3.up*.12f;
                        var socket=j[Hip]+side*(sign*.175f);
                        j[foot-1]=Bend(socket,j[foot],forward+side*.21f*sign,.397f);
                    }
                    j[Hand]=j[Head]+p.Turn*(new Vector3(.387f,-.328f,.467f)+(Calm?Vector3.zero:ShadowBox(i)));
                    j[Elbow]=Bend(j[Chest]+side*.265f,j[Hand],side*.76f-Vector3.up,.424f);
                    p.Shoulder=side*.263f;
                    p.PelvisAxis=side;
                }
                else
                {
                    // Both views draw the same mass centres used by host contact.
                    // The camera and local anticipation never move a damage zone.
                    // Updates played back by a guest are already smooth.
                    float alpha=fresh?1:1-Mathf.Exp(-(hosting?52:120)*dt);
                    if(p.Freeze>0 && !isMine) alpha*=.12f;
                    var points=seen[i];
                    void Follow(int node,Zone area)
                    {
                        p.Filtered[node]=Vector3.Lerp(p.Filtered[node],points[(int)area],alpha);
                        j[node]=pos+p.Filtered[node];
                    }
                    Follow(Hip,Zone.Hips);
                    Follow(Chest,Zone.Chest);
                    Follow(Head,Zone.Head);
                    Follow(Elbow,Zone.Upper);
                    Follow(Hand,Zone.Hand);
                    Follow(KneeL,Zone.LShin);
                    Follow(KneeR,Zone.RShin);
                    Follow(BootL,Zone.LFoot);
                    Follow(BootR,Zone.RFoot);
                    var shoulder=points[(int)Zone.Shoulder]-points[(int)Zone.Chest];
                    var hips=2*(points[(int)Zone.RThigh]-points[(int)Zone.LThigh])
                            -(points[(int)Zone.RShin]-points[(int)Zone.LShin]);
                    p.Shoulder=Vector3.Lerp(p.Shoulder,shoulder,alpha);
                    p.PelvisAxis=Vector3.Lerp(p.PelvisAxis,hips,alpha);
                    p.Lean=Vector3.ProjectOnPlane(j[Chest]-j[Hip],Vector3.up);
                    int moving=Mathf.Min(1,Mathf.FloorToInt(f.Stride));
                    if(isMine && moving!=p.MovingFoot && p.MovingFoot>=0 && Mathf.Abs(pos.y)<.01f && f.Velocity.sqrMagnitude>.4f)
                        PlayEffect(3);
                    p.MovingFoot=moving;
                    if(f.Grip!=0)
                    {
                        p.ViewGlove=Vector3.zero;
                        var point=f.Grip==1 ? shown[1-i]+(view[1-i].Floored?seen[1-i][(int)Zone.Chest]:Vector3.up*1.14f) : f.Anchor;
                        Link(p.Line,j[Hand],point,.049f);
                    }
                    else if(isMine && !f.Floored)
                    {
                        var aim=Quaternion.Euler(pitch,yaw,0);
                        if(hand.Swing>0 && hand.StrikeDir.sqrMagnitude>.1f)
                            aim=Quaternion.Slerp(aim,Quaternion.LookRotation(hand.StrikeDir)*Quaternion.Euler(hand.StrikePitch,0,0),swing);
                        var fist=motion.Glove(f.ArmLoss,f.Reach+PunchSpec.For(visualKind).Range,true);
                        fist=Vector3.Lerp(fist,new Vector3(.301f,-.215f,.771f),p.GuardBlend);
                        if(hand.Sprinting) 
                        {
                            float sway=Mathf.Min(1,shake*.5f);
                            fist+=new Vector3(-.05f,-.1f+.05f*sway*Mathf.Sin(p.Stride*Mathf.PI*2),.09f*sway*Mathf.Sin(p.Stride*Mathf.PI));
                        }
                        fist.x+=Mathf.InverseLerp(35,76,pitch)*.24f;
                        // The glove swings with the steps. The punch itself keeps its path.
                        float jog=Mathf.InverseLerp(.8f,4.4f,OwnVelocity.magnitude)*Mathf.Min(1,shake*.5f)*(1-swing);
                        fist+=new Vector3(Mathf.Sin(p.Stride*Mathf.PI)*.022f,-Mathf.Abs(Mathf.Sin(p.Stride*Mathf.PI))*.026f,0)*jog;
                        // Keep the player's view glove in frame through quick turns.
                        // Filter the offset in aim space. Mouse look stays immediate.
                        p.ViewGlove=fresh || p.ViewGlove==Vector3.zero?fist:
                            Vector3.Lerp(p.ViewGlove,fist,1-Mathf.Exp(-58*dt));
                        var desired=j[Head]+aim*p.ViewGlove;
                        j[Hand]=desired+Vector3.ClampMagnitude(j[Hand]-desired,.145f)*.47f;
                        j[Elbow]=Vector3.Lerp(j[Elbow],Bend(j[Chest]+p.Shoulder,j[Hand],side*.76f-Vector3.up,.424f),.68f);
                    }
                }
                if(dead)
                {
                    p.Fallen=true;
                    System.Array.Copy(j,p.Before,j.Length);
                    var launch=Vector3.ClampMagnitude(f.Velocity,8)*.57f;
                    for(int n=0;n<j.Length;n++)
                    {
                        float weight=n==Head ? 1.4f : n==Hip ? .86f : n>=KneeL ? .25f : 1;
                        p.Last[n]=j[n]-(launch*weight+side*(n%2==0?1:-1)*.82f+Vector3.up*(n==Hand ? 3.85f : 1.2f))/90;
                    }
                    if(pos.y<-.15f) PlayEffect(4);
                }
            }
            if(p.Fallen) Ragdoll(p,dt);
            Celebrate(i,p,dead,isMine,dt);
            if(p.Fallen) j=Between(p);
            p.Line.gameObject.SetActive(f.Grip!=0 && !dead);
            var upright=Quaternion.FromToRotation(Vector3.up,(j[Chest]-j[Hip]).normalized)*p.Turn;
            var pelvis=p.Turn;
            if(!p.Fallen)
            {
                var spine=(j[Chest]-j[Hip]).normalized;
                var facing=Vector3.Cross(p.Shoulder,spine);
                if(facing.sqrMagnitude>.004f) upright=Quaternion.LookRotation(facing,spine);
                var hipFacing=Vector3.Cross(p.PelvisAxis,Vector3.up);
                if(hipFacing.sqrMagnitude>.004f)pelvis=Quaternion.LookRotation(hipFacing);
            }
            else pelvis=upright;
            var across=pelvis*Vector3.right;
            p.Shorts.SetPositionAndRotation(j[Hip],pelvis);
            p.Body.SetPositionAndRotation(Vector3.Lerp(j[Hip],j[Chest],.585f),upright);
            p.Face.gameObject.SetActive(!isMine);
            ShowLook(i,p,f,dead,lobby,dt);
            p.Body.gameObject.SetActive(!isMine);
            p.Shorts.gameObject.SetActive(!isMine);
            p.Upper.gameObject.SetActive(!isMine);
            p.Forearm.gameObject.SetActive(!isMine || !p.Fallen);
            p.Face.SetPositionAndRotation(j[Head],Quaternion.Euler(f.Body.Rotation)*upright*Quaternion.Euler(f.Pitch*.64f,wind*-16,(i==0 ? -6:5)-10*swing+Mathf.Sin(Time.time*8)*p.Shock*18+Mathf.Sin(Time.time*4)*2));
            for(int k=0;k<2;k++)
            {
                int boot=k==0 ? BootL : BootR;
                float sign=k*2-1;
                Limb(p.Legs[k*2],j[Hip]+across*sign*.163f,j[boot-1],pelvis);
                Limb(p.Legs[k*2+1],j[boot-1],j[boot],pelvis);
                float lift=Mathf.Clamp01((j[boot].y-pos.y-.12f)*9);
                if(fresh || lobby || p.Fallen)p.BootTurn[k]=pelvis;
                else p.BootTurn[k]=Quaternion.Slerp(p.BootTurn[k],pelvis,1-Mathf.Exp(-(2+28*lift)*dt));
                p.Boots[k].SetPositionAndRotation(j[boot],p.Fallen ? upright :
                    p.BootTurn[k]*Quaternion.Euler(-lift*23,sign*16,0));
            }
            Limb(p.Upper,j[Chest]+(p.Fallen?across*.265f:p.Shoulder),j[Elbow],upright);
            Limb(p.Forearm,j[Elbow],j[Hand],upright);
            Vector3 axis=j[Hand]-j[Elbow];
            p.Glove.SetPositionAndRotation(j[Hand],axis.sqrMagnitude>.0001f ? Quaternion.LookRotation(axis)*Quaternion.Euler(0,0,-21-swing*43) : p.Turn);
            Liven(i,p,f,fresh,lobby,dt);
            ShowEquipment(i,p,f,swing);
            p.Shadow.gameObject.SetActive(!dead && Mathf.Abs(pos.x)<RingMatch.Edge && Mathf.Abs(pos.z)<RingMatch.Edge);
            p.Shadow.position=new Vector3(pos.x,.005f,pos.z);
        }

        // The face shows what the player can already see: a landed hit, a stagger, a fall or a knockout.
        static void ShowLook(int i,Puppet p,RingMatch.Fighter f,bool dead,bool lobby,float dt)
        {
            if(!p.Looks[0]) return;
            p.Ouch=p.Shock>.3f?.5f:Mathf.Max(0,p.Ouch-dt);
            int look=lobby?0:dead?2:p.Ouch>0 || f.State!=Footing.Standing || f.Teeter>0?1:0;
            // Blink every few seconds, sometimes twice.
            float beat=Mathf.Repeat(Time.unscaledTime+i*1.7f,7.3f);
            if(look==0 && (beat<.11f || beat>.24f && beat<.34f || beat>3.6f && beat<3.71f)) look=3;
            for(int k=0;k<p.Looks.Length;k++) if(p.Looks[k] && p.Looks[k].activeSelf!=(k==look)) p.Looks[k].SetActive(k==look);
        }

        static readonly float[] Radius={.227f,.26f,.314f*RingBody.HeadScale,.117f,.22f,.124f,.137f,.124f,.137f};
        const float RagdollStep=1f/90;
        // The body falls in fixed steps. Without this it would judder on every screen that does not show 90 frames.
        static Vector3[] Between(Puppet p)
        {
            for(int n=0;n<p.Drawn.Length;n++) p.Drawn[n]=Vector3.Lerp(p.Before[n],p.Joints[n],p.Rest/RagdollStep);
            return p.Drawn;
        }
        static void Ragdoll(Puppet p,float dt)
        {
            const float tick=RagdollStep;
            if (p.Joints[Head].y < -12) return;
            p.Rest+=dt;
            var j=p.Joints;
            void Rod(int a,int b,float distance)
            {
                var delta=j[b]-j[a];
                var offset=.5f*(delta-delta.normalized*distance);
                j[a]+=offset;
                j[b]-=offset;
            }
            while(p.Rest>=tick)
            {
                p.Rest-=tick;
                System.Array.Copy(j,p.Before,j.Length);
                for(int n=0;n<j.Length;n++)
                {
                    var pos=j[n];
                    var delta=(pos-p.Last[n])*.993f;
                    p.Last[n]=pos;
                    j[n]=pos+delta-Vector3.up*(15*tick*tick);
                }
                for(int k=0;k<7;k++)
                {
                    Rod(Hip,Chest,.455f); Rod(Chest,Head,.445f); Rod(Hip,Head,.83f);
                    Rod(Chest,Elbow,.4f); Rod(Elbow,Hand,.392f);
                    Rod(Hip,KneeL,.41f); Rod(KneeL,BootL,.392f);
                    Rod(Hip,KneeR,.41f); Rod(KneeR,BootR,.392f);
                    Rod(KneeL,KneeR,.447f);
                    for(int n=0;n<j.Length;n++)
                    {
                        if(j[n].y<Radius[n] && j[n].y>-.22f && Mathf.Abs(j[n].x)<=RingMatch.Edge && Mathf.Abs(j[n].z)<=RingMatch.Edge)
                        {
                            var vel=j[n]-p.Last[n];
                            j[n].y=Radius[n];
                            p.Last[n]=j[n]-new Vector3(vel.x*.76f,Mathf.Abs(vel.y)*.24f,vel.z*.76f);
                        }
                    }
                }
                if(j[Head].y < -12) { p.Rest=0; return; }
            }
        }
    }
}
