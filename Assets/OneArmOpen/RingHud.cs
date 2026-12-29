using UnityEngine;
using UnityEngine.InputSystem;

namespace OneArmOpen
{
    // The match screen. Bottom left: the local fighter only. The rival's health, stamina and
    // stun are never drawn. Players judge the rival by how they move.
    public sealed partial class RingGame
    {
        const float HudWidth=348, HudHeight=112;
        float healthTrail=1, staminaShown=1, breathFlash;
        bool showControls;

        internal struct Status
        {
            internal string Text;
            internal Color Color;
            // 0 to 1 draws a meter, below 0 plain text.
            internal float Fill;
        }
        readonly Status[] statuses=new Status[6];

        static void Round(Rect rect,Color color,float radius)
        {
            if(Event.current.type==EventType.Repaint)
                GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        // The interface draws in linear light, which washes strong colours out. This keeps them as chosen.
        static Color Vivid(Color c)
        {
            if(QualitySettings.activeColorSpace!=ColorSpace.Linear) return c;
            var v=c.linear; v.a=c.a;
            return v;
        }

        // Only effects that are active now, the most urgent first.
        static int Statuses(RingMatch.Fighter me,Status[] into)
        {
            int count=0;
            void Add(string text,Color color,float fill=-1)
            {
                if(count<into.Length) into[count++]=new Status { Text=text, Color=color, Fill=fill };
            }
            if(me.State==Footing.Staggered) Add("STAGGERED",Amber);
            if(me.State==Footing.StandingAgain) Add("PROTECTED",Blue);
            if(me.Stun>=1) Add("STUN",Color.Lerp(Amber,Red,me.Stun*.01f),me.Stun*.01f);
            if(!me.Floored)
            {
                if(me.Open>0) Add("OFF BALANCE",Red);
                if(me.Energy<me.Price(PunchKind.Jab)) Add("WINDED",Red);
                if(me.Guard) Add("GUARD UP",Blue);
            }
            int Worst(int from,int to)
            {
                int worst=0;
                for(int i=from;i<to;i++) worst=Mathf.Max(worst,me.Body.Injury[i]);
                return worst;
            }
            const int hurt=25;
            if(Worst(0,2)>=hurt) Add("HEAD HURT",Vital(Worst(0,2)));
            if(Worst(2,5)>=hurt) Add("BODY HURT",Vital(Worst(2,5)));
            if(Worst(5,9)>=hurt) Add("WEAK ARM",Vital(Worst(5,9)));
            if(Worst(9,15)>=hurt) Add("SORE LEGS",Vital(Worst(9,15)));
            return count;
        }

        // Green: any punch. Amber: only lighter ones. Red: not even a jab.
        static Color BreathColor(RingMatch.Fighter me)
            => me.Energy>=me.Price(PunchKind.Charged)?Lime:me.Energy>=me.Price(PunchKind.Jab)?Amber:Red;

        void HudMotion(bool fresh,float dt)
        {
            float health=Mathf.Clamp01(view[LocalIndex].HP/(float)view[LocalIndex].MaxHP);
            float stamina=Mathf.Clamp01(Mine.Energy/view[LocalIndex].MaxStamina);
            if(fresh || health>healthTrail) healthTrail=health;
            // The lost part stays visible for a moment.
            else if(Time.unscaledTime-hurtAt>.45f) healthTrail=Mathf.MoveTowards(healthTrail,health,dt*.8f);
            staminaShown=fresh?stamina:Mathf.Lerp(staminaShown,stamina,1-Mathf.Exp(-26*dt));
            breathFlash=Mathf.MoveTowards(breathFlash,0,dt*2.6f);
            var keys=Keyboard.current;
            if(keys!=null && Application.isFocused && keys.f1Key.wasPressedThisFrame) KeepControls(!showControls);
        }

        void KeepControls(bool keep)
        {
            showControls=keep;
            PlayerPrefs.SetInt("hud.controls",keep?1:0);
        }

        void LocalHud(float h)
        {
            var me=view[LocalIndex];
            // The guest's stamina includes punches already on their way to the host.
            var mine=Mine;
            Color team=LocalIndex==0?Blue:Red;
            var box=new Rect(16,h-16-HudHeight,HudWidth,HudHeight);
            Round(box,Panel,14);
            Figure(box.x+10,box.y+7,me);

            float x=box.x+84, width=box.xMax-14-x;
            Text(new Rect(x,box.y+7,120,18),"HEALTH",micro,Muted);
            Text(new Rect(box.xMax-94,box.y+7,80,18),me.HP.ToString(),digits,Paper);
            var bar=new Rect(x,box.y+27,width,14);
            Round(bar,Rail,7);
            float health=Mathf.Clamp01(me.HP/(float)me.MaxHP);
            if(healthTrail>health) Level(bar,healthTrail,Paper,7);
            Level(bar,health,team,7);

            // The biggest thing in the corner: how much fight is left right now.
            Color breath=BreathColor(mine);
            Text(new Rect(x,box.y+46,120,18),"STAMINA",micro,breath);
            Text(new Rect(box.xMax-94,box.y+46,80,18),Mathf.FloorToInt(mine.Energy).ToString(),digits,breath);
            bar=new Rect(x,box.y+66,width,32);
            Round(new Rect(bar.x-3,bar.y-3,bar.width+6,bar.height+6),Vivid(Color.Lerp(Ink,Red,breathFlash)),12);
            Round(bar,Rail,10);
            Level(bar,staminaShown,breath,10);
            // Marks what an overhand and a charged punch need.
            foreach(var kind in HeavyMarks)
            {
                float at=mine.Price(kind)/me.MaxStamina;
                if(at<1) Fill(new Rect(bar.x+bar.width*at-1,bar.y,2,bar.height),new Color(Ink.r,Ink.g,Ink.b,.55f));
            }

            // A bar for mana can take the free row above these later.
            int count=Statuses(mine,statuses);
            for(int i=0;i<count;i++) Chip(new Rect(16+i%3*118,box.y-30-i/3*28,112,24),statuses[i]);
            float top=box.y-30-(count+2)/3*28;
            if(me.Gear!=Kit.Glove && !me.Floored)
                Chip(new Rect(16,top,230,24),new Status { Text=gearLines[(int)me.Gear], Color=Lime, Fill=-1 });
            float age=Time.unscaledTime-hurtAt;
            if(age<1.2f)
            {
                // Damage taken, beside the health bar.
                var note=new Rect(box.xMax+10,box.y+4,218,30);
                Round(note,Panel,12);
                Text(note,hurtText,smallCenter,hurtFlash>.4f?Paper:Red);
            }
        }
        static readonly PunchKind[] HeavyMarks={PunchKind.Overhand,PunchKind.Charged};

        static void Level(Rect bar,float value,Color color,float radius)
        {
            if(value<=0) return;
            float width=Mathf.Max(3,bar.width*Mathf.Clamp01(value));
            Round(new Rect(bar.x,bar.y,width,bar.height),Vivid(color),Mathf.Min(radius,width*.5f));
        }

        void Chip(Rect rect,Status status)
        {
            Round(rect,Panel,12);
            Text(new Rect(rect.x+11,rect.y,rect.width-14,status.Fill<0?rect.height:rect.height-5),status.Text,micro,status.Color);
            if(status.Fill<0) return;
            var bar=new Rect(rect.x+11,rect.yMax-7,rect.width-22,4);
            Round(bar,Rail,2);
            Level(bar,status.Fill,status.Color,2);
        }

        // Back view, so the fighter's right is also the player's right.
        void Figure(float x,float y,RingMatch.Fighter me)
        {
            var body=me.Body;
            void Part(Zone zone,float dx,float dy,float width,float height)
            {
                const float s=.82f;
                var color=Vital(body.Injury[(int)zone]);
                if(body.LastZone==(int)zone) color=Color.Lerp(color,Color.white,hurtFlash*.83f);
                Round(new Rect(x+(dx-14)*s,y+(dy-34)*s,width*s,height*s),Vivid(color),Mathf.Min(width,height)*.28f*s);
            }
            Part(Zone.Head,23,34,24,22);
            Part(Zone.Neck,30,57,10,5);
            Part(Zone.Chest,19,63,30,17);
            Part(Zone.Belly,23,81,24,11);
            Part(Zone.Hips,20,93,30,10);
            Part(Zone.Shoulder,50,63,10,10);
            Part(Zone.Upper,53,74,9,14);
            Part(Zone.Forearm,56,89,9,13);
            Part(Zone.Hand,53,103,14,12);
            Part(Zone.LThigh,20,104,13,19);
            Part(Zone.LShin,18,124,12,15);
            Part(Zone.LFoot,14,140,16,8);
            Part(Zone.RThigh,37,104,13,19);
            Part(Zone.RShin,40,124,12,15);
            Part(Zone.RFoot,40,140,16,8);
        }

        void ScorePlate(float center)
        {
            var box=new Rect(center-150,14,300,66);
            Round(box,Panel,16);
            string left=LocalIndex==0?"YOU":"BLUE", right=LocalIndex==1?"YOU":practice?"CPU":"RED";
            Text(new Rect(box.x+12,box.y+8,76,20),left,centerStyle,Blue);
            Text(new Rect(box.xMax-88,box.y+8,76,20),right,centerStyle,Red);
            Round(new Rect(LocalIndex==0?box.x+26:box.xMax-74,box.y+31,48,4),Vivid(LocalIndex==0?Blue:Red),2);
            Text(new Rect(center-62,box.y+3,52,40),score[0].ToString(),scoreStyle,Blue);
            Text(new Rect(center-10,box.y+3,20,38),":",scoreStyle,Paper);
            Text(new Rect(center+10,box.y+3,52,40),score[1].ToString(),scoreStyle,Red);
            Text(new Rect(box.x,box.y+42,box.width,20),FirstTo(targetWins),smallCenter,Muted);
        }
        GUIStyle smallCenter;
        int firstToCount=-1;
        string firstTo="";
        string FirstTo(int wins)
        {
            if(wins!=firstToCount) { firstToCount=wins; firstTo="FIRST TO "+wins; }
            return firstTo;
        }

        // Shown before a round, with the mouse free, or always with F1. Bottom right.
        // Closer together when the connection readout and the condition list are both on screen.
        int ControlRow => showMeters && freePointer && InRing ? 16:19;

        Rect ControlBox(float w,float h)
        {
            bool paused=freePointer && InRing;
            // The result of the round needs the room.
            if(phase==RingMatch.Stage.RoundOver || !paused && !showControls && phase!=RingMatch.Stage.Ready) return default;
            const float width=346;
            float height=16+ControlKeys.Length*ControlRow;
            // Above the connection readout, or above Leave after a match.
            float below=showMeters?168:InRing?16:58;
            return new Rect(w-16-width,h-height-below,width,height);
        }

        void ControlList(float w,float h)
        {
            var box=ControlBox(w,h);
            float x=box.x, y=box.y, width=box.width;
            if(width<=0) return;
            Round(box,Panel,12);
            for(int i=0;i<ControlKeys.Length;i++)
            {
                Text(new Rect(x+14,y+5+i*ControlRow,142,25),ControlKeys[i],micro,Lime);
                Text(new Rect(x+158,y+5+i*ControlRow,width-164,25),ControlUses[i],smallStyle,Paper);
            }
        }

        // Mouse free during a match: details that would only distract while fighting.
        void PauseDetails(float w,float h)
        {
            // Between the player's own bars and the buttons.
            var live=new Rect(w*.5f-140,h-49,280,34);
            Round(live,Panel,12);
            Text(live,practice?"PAUSED   /   ESC  RESUME":"MATCH STILL LIVE   /   ESC  RESUME",smallCenter,Lime);
            float x=w-189;
            var body=view[LocalIndex].Body;
            Round(new Rect(x,12,173,38+RingBody.N*16),Panel,12);
            Text(new Rect(x+12,17,150,22),"CONDITION",labelStyle,Paper);
            for(int i=0;i<RingBody.N;i++)
            {
                Text(new Rect(x+12,39+i*16,119,24),RingBody.Labels[i],smallStyle,Paper);
                Text(new Rect(x+119,39+i*16,42,24),(100-body.Injury[i])+"%",digits,Vital(body.Injury[i]));
            }
            PauseMenu(w,h);
        }
    }
}
