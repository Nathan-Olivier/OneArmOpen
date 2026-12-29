using UnityEngine;

namespace OneArmOpen
{
    // What the player sees when a hit lands. Everything starts from the host's record of the hit,
    // so nothing shows before the host has decided it, and nothing here can change the match.
    public sealed partial class RingGame
    {
        // One word per body part, in the order of Zone.
        static readonly string[] HitNames={"HEAD","NECK","CHEST","BELLY","HIPS","SHOULDER","ARM","ARM","GLOVE",
            "LEG","LEG","FOOT","LEG","LEG","FOOT"};

        struct Pop
        {
            internal Vector3 At;
            internal string Text, Note;
            internal Color Color;
            internal float Born, Lift, Size;
            internal bool Burst;
        }
        readonly Pop[] pops=new Pop[6];
        int nextPop;
        string hurtText="";
        float hurtAt=-9, hurtFlash;
        Vector3 kickSide;
        float kickAt=-9, kickPower, viewPunch;
        Texture2D starShape, burstShape;
        GUIStyle popStyle, noteStyle;
        // The player asked for as little motion as possible.
        bool Calm => shake==0;


        static string HitText(RingMatch.Fighter struck,int damage)
            => struck.HitResult==Result.Block && damage==0 && struck.Has(Perk.PerfectBlock)?"PERFECT BLOCK":(struck.HitResult==Result.Block?"BLOCKED":HitNames[Mathf.Clamp(struck.Body.LastZone,0,RingBody.N-1)])
                +" \u2014 "+damage+" DAMAGE";

        static string HitNote(RingMatch.Fighter struck)
            => struck.HitResult==Result.Counter?"COUNTER":struck.HitResult!=Result.Block && struck.HitDepth>1?struck.HitDepth+" HIT COMBO":"";

        void ClearFeedback()
        {
            for(int i=0;i<pops.Length;i++) pops[i].Text=null;
            hurtFlash=0;
            hurtAt=kickAt=-9;
        }

        // Fighter i was struck. After a pause of the line several hits can arrive together: show their sum.
        void ShowHit(int i,RingMatch.Fighter f,int hits,int damage)
        {
            string text=hits>1?hits+" HITS \u2014 "+damage+" DAMAGE":HitText(f,damage), note=hits>1?"":HitNote(f);
            // The hit that ends the round feels heavy, even when little health was left to take.
            int force=f.Cause==Defeat.Health?Mathf.Max(damage,24):damage;
            bool heavy=(hits>1 || f.HitResult!=Result.Block) && force>=feedback.heavyDamage;
            float weight=Mathf.Clamp01(force/30f);
            puppets[i].Shock=Mathf.Clamp(force*.066f,.25f,1.42f);
            // The struck side gives way and the glove flattens.
            float dent=Mathf.Lerp(9,24,weight);
            if(f.Body.LastZone<=(int)Zone.Neck) puppets[i].HeadSquash.Speed-=dent; else puppets[i].BodySquash.Speed-=dent;
            puppets[1-i].GloveSquash.Speed-=dent;
            var dir=view[1-i].StrikeDir;
            // A ram has no swing of its own: it comes from where the other one stands.
            if(f.HitKind==PunchKind.Running)
            {
                var from=Vector3.ProjectOnPlane(shown[i]-shown[1-i],Vector3.up);
                if(from.sqrMagnitude>.01f) dir=from.normalized;
            }
            if(!Calm && phase==RingMatch.Stage.Fighting && f.HitResult!=Result.Block)
            {
                puppets[i].Freeze=puppets[i].FreezeLength=Mathf.Lerp(feedback.hitStop,feedback.hitStopHeavy,Mathf.InverseLerp(8,28,force));
                puppets[i].FreezeAt=shown[i];
            }
            if(heavy) Dust(shown[i]+seen[i][Mathf.Clamp(f.Body.LastZone,0,RingBody.N-1)]+f.HitSpot,4,.12f,2.4f);
            if(i==LocalIndex)
            {
                hurtFlash=heavy?1:.6f;
                hurtText=text;
                hurtAt=Time.unscaledTime;
                Kick(dir,feedback.hurtShake*(heavy?1:.35f)*Mathf.Lerp(.5f,1.2f,weight));
            }
            else
            {
                var zone=Mathf.Clamp(f.Body.LastZone,0,RingBody.N-1);
                AddPop(shown[i]+seen[i][zone]+f.HitSpot,text,note,
                    hits==1 && f.HitResult==Result.Block?Muted:hits==1 && f.HitResult==Result.Counter?Lime:heavy?Amber:Paper,heavy?1.35f:1,true);
                float felt=feedback.landedShake*(heavy?1:.55f)*Mathf.Lerp(.5f,1.2f,weight);
                if(f.HitResult!=Result.Block) { Kick(-dir,felt); viewPunch=Mathf.Max(viewPunch,felt); }
            }
            PlayEffect(1,Mathf.Clamp(.54f+force*.027f,.6f,1.34f));
        }

        // The rival lost balance. Their exact stun stays hidden.
        void ShowState(int i,Footing before,Footing now)
        {
            if(i==LocalIndex || before==now || now!=Footing.Staggered && now!=Footing.Downed) return;
            bool down=now==Footing.Downed;
            AddPop(shown[i]+seen[i][(int)Zone.Head]+Vector3.up*.62f,down?"KNOCKDOWN!":"STAGGERED","",down?Red:Amber,down?1.6f:1,false);
        }

        void AddPop(Vector3 at,string text,string note,Color color,float size,bool burst)
        {
            // Older messages make room.
            for(int i=0;i<pops.Length;i++) if(pops[i].Text!=null) pops[i].Lift+=30*size;
            pops[nextPop]=new Pop { At=at, Text=text, Note=note, Color=color, Size=size, Burst=burst, Born=Time.unscaledTime };
            nextPop=(nextPop+1)%pops.Length;
        }

        void Kick(Vector3 dir,float power)
        {
            // In a trade the harder hit is the one to feel.
            if(power<=0 || power<kickPower*Mathf.Exp(-(Time.unscaledTime-kickAt)*9)) return;
            kickSide=Quaternion.Euler(0,-yaw,0)*dir;
            kickPower=power;
            kickAt=Time.unscaledTime;
        }

        // A short, fading rattle. Aim itself never moves.
        Vector3 KickNow()
        {
            float t=Time.unscaledTime-kickAt;
            if(t>.5f) return Vector3.zero;
            float wave=Mathf.Cos(t*36)*Mathf.Exp(-t*9)*kickPower;
            return new Vector3(kickSide.x*.05f,-.03f,-kickSide.x*4-1.2f)*wave;
        }

        bool OnScreen(Vector3 world,float scale,out Vector2 at,out float away)
        {
            var v=ringCamera.WorldToScreenPoint(world);
            at=new Vector2(v.x,Screen.height-v.y)/scale;
            away=v.z;
            return away>.05f;
        }

        void DrawFeedback(float w,float h,float scale)
        {
            if(!ringCamera || Event.current.type!=EventType.Repaint) return;
            DrawStars(scale);
            float now=Time.unscaledTime;
            var plain=GUI.matrix;
            for(int i=0;i<pops.Length;i++)
            {
                ref var pop=ref pops[i];
                if(pop.Text==null) continue;
                float age=now-pop.Born;
                float life=feedback.numberTime*Mathf.Lerp(.85f,1.25f,pop.Size-1);
                if(age>life) { pop.Text=null; continue; }
                if(!OnScreen(pop.At,scale,out var at,out float away)) continue;
                if(pop.Burst && age<feedback.markerTime)
                {
                    float t=age/feedback.markerTime;
                    float size=Mathf.Clamp(95/Mathf.Max(.6f,away),34,96)*pop.Size*(Calm?.8f:Mathf.Lerp(.55f,1.1f,1-(1-t)*(1-t)));
                    var glow=pop.Color; glow.a=(1-t)*.9f;
                    GUI.matrix=plain*Matrix4x4.TRS(at,Quaternion.Euler(0,0,i*37),Vector3.one);
                    GUI.DrawTexture(new Rect(-size*.5f,-size*.5f,size,size),burstShape,ScaleMode.StretchToFill,true,0,Vivid(glow),0,0);
                    GUI.matrix=plain;
                }
                // Beside the contact point, not on top of the rival.
                float fade=Mathf.Clamp01((life-age)*4);
                float rise=pop.Lift+(Calm?0:26*Mathf.Sqrt(age/life));
                float width=300*pop.Size;
                var spot=new Rect(Mathf.Clamp(at.x+(pop.Burst?Mathf.Clamp(125/Mathf.Max(.6f,away),44,130):-width*.5f),12,w-width-12),Mathf.Clamp(at.y-38-rise,96,h-230),width,28*pop.Size);
                popStyle.fontSize=Mathf.RoundToInt(17*pop.Size*(Calm?1:1+.35f*Mathf.Clamp01(1-age*9)));
                popStyle.alignment=pop.Burst?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
                Outlined(spot,pop.Text,popStyle,pop.Color,fade);
                if(pop.Note.Length>0) Outlined(new Rect(spot.x,spot.y-19,width,20),pop.Note,noteStyle,Lime,fade);
            }
        }

        static void Outlined(Rect rect,string text,GUIStyle style,Color color,float alpha)
        {
            var dark=Ink; dark.a=alpha*.85f;
            color.a*=alpha;
            Text(new Rect(rect.x+1.5f,rect.y+1.5f,rect.width,rect.height),text,style,dark);
            Text(new Rect(rect.x-1,rect.y-1,rect.width,rect.height),text,style,dark);
            Text(rect,text,style,color);
        }

        // Cartoon stars around the rival's head. A few while staggered, more on the floor.
        void DrawStars(float scale)
        {
            int i=1-LocalIndex;
            var f=view[i];
            int count=f.HP<=0?0:f.State==Footing.Downed?5:f.State==Footing.Staggered?3:0;
            if(count==0 || phase!=RingMatch.Stage.Fighting) return;
            var head=shown[i]+seen[i][(int)Zone.Head]+Vector3.up*.38f;
            float turn=Calm?0:Time.unscaledTime*3.4f;
            for(int k=0;k<count;k++)
            {
                float a=turn+k*Mathf.PI*2/count;
                if(!OnScreen(head+new Vector3(Mathf.Cos(a)*.34f,Mathf.Sin(a*2)*.03f,Mathf.Sin(a)*.34f),scale,out var at,out float away)) continue;
                float size=Mathf.Clamp(38/Mathf.Max(.7f,away),9,30);
                GUI.DrawTexture(new Rect(at.x-size*.5f,at.y-size*.5f,size,size),starShape,ScaleMode.StretchToFill,true,0,Vivid(Amber),0,0);
            }
        }

        void MakeShapes()
        {
            if(!starShape) starShape=StarShape("Star",5,.45f);
            if(!burstShape) burstShape=StarShape("Burst",11,.58f);
        }

        static Texture2D StarShape(string label,int points,float inner)
        {
            const int size=96;
            var shape=new Texture2D(size,size,TextureFormat.RGBA32,false) { name=label, wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave };
            var pixels=new Color32[size*size];
            float half=size*.5f, step=Mathf.PI/points;
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float dx=x+.5f-half, dy=y+.5f-half;
                // Distance to the straight edge between a tip and the notch beside it.
                float a=Mathf.Abs(Mathf.Repeat(Mathf.Atan2(dx,dy)+step,2*step)-step);
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float outer=half-1.5f, notch=outer*inner;
                var tip=new Vector2(outer,0);
                var low=new Vector2(Mathf.Cos(step),Mathf.Sin(step))*notch;
                var p=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                var edge=(low-tip).normalized;
                float inside=(p.x-tip.x)*edge.y-(p.y-tip.y)*edge.x;
                pixels[y*size+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(.5f-inside)));
            }
            shape.SetPixels32(pixels);
            shape.Apply(false,true);
            return shape;
        }

        void DisposeShapes()
        {
            if(starShape) Destroy(starShape);
            if(burstShape) Destroy(burstShape);
        }
    }
}
