using UnityEngine;
using UnityEngine.InputSystem;

namespace OneArmOpen
{
    // The card table between two rounds, and the small cards during the fight. Everything here is drawing and input:
    // the host deals the cards and confirms every choice.
    public sealed partial class RingGame
    {
        const float CardWide=236, CardHigh=346;
        struct Tile { internal float X, Y, Turn, Size, Flip, Dim; internal Vector2 Speed; }
        readonly Tile[] tiles=new Tile[3];
        // The card in focus, or KeepRow for keeping everything as it is. A second press takes it.
        const int KeepRow=3;
        int focus=-1, asked=-1, dealtRound=-1;
        float dealtAt, askedAt;
        bool table, byMouse;
        GUIStyle cardName, cardLine, cardLess, cardSmall;
        // When a card of player i in slot s last did something, for the icons in the fight.
        readonly float[] workedAt={-9,-9,-9,-9,-9,-9,-9,-9};
        readonly int[] workedSeen=new int[2];

        int Offerer => view[LocalIndex].Choice==RingMatch.Watching ? 1-LocalIndex : LocalIndex;

        int painted;
        void CardFrame()
        {
            // The pictures are painted while nobody is fighting, one a frame, so the first deal does not stutter.
            if(phase==RingMatch.Stage.Waiting && painted<Loadout.Count && !Application.isBatchMode) CardArt(painted++);
            for(int i=0;i<2;i++)
            {
                int now=view[i].Worked;
                for(int s=0;s<Loadout.Slots;s++) if((now>>s*2&3)!=(workedSeen[i]>>s*2&3)) workedAt[i*4+s]=Time.unscaledTime;
                workedSeen[i]=now;
            }
            if(phase!=RingMatch.Stage.Draft) { table=false; return; }
            var me=view[LocalIndex];
            if(!table || dealtRound!=round)
            {
                table=true;
                dealtRound=round;
                dealtAt=Time.unscaledTime;
                focus=asked=-1;
                for(int i=0;i<3;i++) tiles[i]=new Tile { Y=620, Size=.8f, Flip=-1 };
            }
            // The host has not taken this choice, for example because the time ran out first.
            if(asked>=0 && me.Choice==RingMatch.Choosing && Time.unscaledTime-askedAt>1.5f) asked=-1;
            if(me.Choice==RingMatch.Choosing && asked<0 && Application.isFocused && Time.unscaledTime-dealtAt>.35f) CardKeys();
            MoveTiles(Mathf.Min(.05f,Time.unscaledDeltaTime));
        }

        void CardKeys()
        {
            var keys=Keyboard.current;
            if(keys==null) return;
            int row=keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame?0:
                keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame?1:
                keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame?2:
                keys.qKey.wasPressedThisFrame?KeepRow:-1;
            if(row>=0)
            {
                if(focus==row && !byMouse) Take(row);
                else { focus=row; byMouse=false; }
                return;
            }
            int step=(keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame?1:0)-(keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame?1:0);
            if(step!=0) { focus=focus<0 || focus==KeepRow?1:Mathf.Clamp(focus+step,0,2); byMouse=false; }
            if(focus>=0 && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)) Take(focus);
        }

        // Seconds after dealing until all three cards lie open.
        const float Readable=1.1f;
        void Take(int row)
        {
            // Clicks left over from the fight must not take a card nobody has seen yet.
            if(asked>=0 || view[LocalIndex].Choice!=RingMatch.Choosing || Time.unscaledTime-dealtAt<Readable) return;
            asked=row;
            askedAt=Time.unscaledTime;
            SendAction(row==KeepRow?RingMatch.Move.Keep:(RingMatch.Move)((int)RingMatch.Move.First+row));
        }

        // Where a card lies when nobody touches it. The mouse is tested against this, so a lifted card never flickers.
        static Rect Rest(int i,float w,float h) => new Rect(w*.5f+(i-1)*262-CardWide*.5f,h*.5f-CardHigh*.5f-18,CardWide,CardHigh);

        void MoveTiles(float dt)
        {
            int who=Offerer, taken=view[who].Choice;
            bool mine=who==LocalIndex;
            if(mine && asked>=0 && taken==RingMatch.Choosing) taken=asked;
            float since=Time.unscaledTime-dealtAt;
            for(int i=0;i<3;i++)
            {
                ref var t=ref tiles[i];
                float start=i*.08f;
                bool rare=Loadout.Cards[view[who].Offers[i]].Rare;
                float x=0, y=0, turn=(i-1)*4, size=mine?1:.8f, dim=0;
                bool chosen=taken==i, gone=taken>=0 && taken!=RingMatch.Watching && !chosen;
                if(mine && taken==RingMatch.Choosing && focus>=0 && focus<3)
                {
                    if(focus==i) { y=-22; size=1.1f; turn=0; }
                    else { x=(i<focus?-1:1)*10; dim=.3f; }
                }
                if(chosen) { x=(1-i)*262; y=-6; size=mine?1.14f:1; turn=0; }
                if(gone) { y=640; turn=(i-1)*14; }
                if(!Calm)
                {
                    turn+=Mathf.Sin(Time.unscaledTime*1.5f+i*2.1f)*1.1f;
                    y+=Mathf.Sin(Time.unscaledTime*1.9f+i*1.7f)*3;
                }
                if(since<start) continue;
                // One spring for all of it, with a little too much at the end.
                float pull=Calm?1:0, stiff=gone?120:210, slow=gone?20:19;
                var at=new Vector2(t.X,t.Y);
                if(pull>0) at=Vector2.Lerp(at,new Vector2(x,y),1-Mathf.Exp(-14*dt));
                else
                    for(float left=dt;left>0;left-=.008f)
                    {
                        float s=Mathf.Min(.008f,left);
                        t.Speed+=((new Vector2(x,y)-at)*stiff-t.Speed*slow)*s;
                        at+=t.Speed*s;
                    }
                t.X=at.x; t.Y=at.y;
                float ease=1-Mathf.Exp(-13*dt);
                t.Turn=Mathf.Lerp(t.Turn,turn,ease);
                t.Size=Mathf.Lerp(t.Size,size,ease);
                t.Dim=Mathf.Lerp(t.Dim,dim,ease);
                // Rare cards turn over last.
                if(since>start+.26f+(rare?.3f:0)) t.Flip=Calm?1:Mathf.MoveTowards(t.Flip,1,dt/.14f);
            }
        }

        void EnsureCardStyles()
        {
            if(cardName!=null) return;
            cardName=Style(23,FontStyle.Bold,TextAnchor.MiddleCenter);
            cardLine=new GUIStyle(Style(15,FontStyle.Bold,TextAnchor.MiddleCenter)){wordWrap=true};
            cardLess=new GUIStyle(Style(13,FontStyle.Bold,TextAnchor.MiddleCenter)){wordWrap=true};
            cardSmall=Style(12,FontStyle.Bold,TextAnchor.MiddleCenter);
        }

        void CardTable(float w,float h)
        {
            EnsureCardStyles();
            Fill(new Rect(0,0,w,h),new Color(.02f,.06f,.13f,.62f));
            var me=view[LocalIndex];
            int who=Offerer;
            bool mine=who==LocalIndex, choosing=me.Choice==RingMatch.Choosing && asked<0;
            var foe=view[1-LocalIndex];
            string title=choosing?"PICK A CARD":mine && foe.Choice==RingMatch.Choosing?"YOUR RIVAL IS STILL CHOOSING":mine?"LOCKED IN":
                view[who].Choice==RingMatch.Choosing?"YOUR RIVAL PICKS A CARD":view[who].Choice==RingMatch.Kept?"YOUR RIVAL KEEPS EVERYTHING":"YOUR RIVAL TAKES";
            Text(new Rect(0,22,w,40),title,scoreStyle,Paper);
            string keep=KeyName((int)Key.Q);
            string help=choosing?(focus==KeepRow?"Press "+keep+" again to keep your cards":focus>=0 && !byMouse?"Press "+(focus+1)+" again to take it":"Click a card, or press 1, 2 or 3   \u00b7   "+keep+" keeps your cards")
                :mine?"":"The winner of a round watches. Now you know what is coming.";
            Text(new Rect(0,58,w,24),help,smallCenter,Muted);
            if(choosing)
                for(int i=0;i<3;i++)
                {
                    var rest=Rest(i,w,h);
                    if(!rest.Contains(pointer)) { if(byMouse && focus==i) focus=-1; continue; }
                    if(Event.current.type==EventType.Repaint && (focus!=i || !byMouse) && Mouse.current!=null && Mouse.current.delta.ReadValue().sqrMagnitude>.01f) { focus=i; byMouse=true; }
                    if(Click(rest)) { focus=i; Take(i); }
                }
            if(Event.current.type==EventType.Repaint)
            {
                for(int pass=0;pass<2;pass++)
                for(int i=0;i<3;i++)
                {
                    // The lifted card lies on top.
                    bool top=focus==i || view[who].Choice==i;
                    if(top!=(pass==1)) continue;
                    var rest=Rest(i,w,h);
                    BigCard(i,view[who].Offers[i],rest.center+new Vector2(tiles[i].X,tiles[i].Y),view[who].Cards,view[1-who].Cards,choosing && focus==i && byMouse);
                }
            }
            // A rope that burns down.
            if(view[0].Choice==RingMatch.Choosing || view[1].Choice==RingMatch.Choosing)
            {
                float left=Mathf.Clamp01(timer/CombatRules.Now.chooseUpgrade), wide=420, x=w*.5f-wide*.5f, y=h-104;
                Round(new Rect(x,y,wide,7),Rail,3.5f);
                Round(new Rect(x,y,Mathf.Max(7,wide*left),7),Vivid(timer<3?Red:Amber),3.5f);
                float glow=Calm?16:16+4*Mathf.Sin(Time.unscaledTime*21);
                Picture(new Rect(x+wide*left-glow*.5f-3,y+3-glow*.5f,glow,glow),burstShape,timer<3?Red:Amber);
            }
            CardRow(w*.5f-452,h-74,LocalIndex,"YOUR CARDS");
            CardRow(w*.5f+20,h-74,1-LocalIndex,"RIVAL'S CARDS");
        }

        static void Picture(Rect rect,Texture art,Color tint)
        {
            var before=GUI.color;
            GUI.color=Vivid(tint);
            GUI.DrawTexture(rect,art);
            GUI.color=before;
        }

        // Everything on the card is drawn around its own centre, so it can be turned over, tilted and lifted as one thing.
        void BigCard(int i,int id,Vector2 at,int own,int rival,bool lean)
        {
            var t=tiles[i];
            // Drawn before the first deal: there is nothing to show yet.
            if(t.Size<=.01f || !table) return;
            var before=GUI.matrix;
            float open=Mathf.Abs(t.Flip)<.04f?.04f:Mathf.Abs(t.Flip);
            var shape=Matrix4x4.identity;
            if(lean && !Calm)
            {
                // The corner under the mouse gives way.
                var off=(pointer-at)/new Vector2(CardWide,CardHigh);
                shape.m01=off.x*-.06f; shape.m10=off.y*-.05f;
                shape.m00=1-Mathf.Abs(off.x)*.05f; shape.m11=1-Mathf.Abs(off.y)*.04f;
            }
            float drop=6+26*Mathf.Max(0,t.Size-1)*5;
            GUI.matrix=before*Matrix4x4.TRS(new Vector3(at.x+drop*.4f,at.y+drop,0),Quaternion.Euler(0,0,t.Turn),new Vector3(t.Size*open,t.Size,1))*shape;
            const float x=-CardWide*.5f, y=-CardHigh*.5f;
            Round(new Rect(x,y,CardWide,CardHigh),new Color(0,0,0,.34f),18);
            GUI.matrix=before*Matrix4x4.TRS(new Vector3(at.x,at.y,0),Quaternion.Euler(0,0,t.Turn),new Vector3(t.Size*open,t.Size,1))*shape;
            if(t.Flip<0) Back(x,y);
            else Front(x,y,id,own,rival,i,t.Dim);
            GUI.matrix=before;
        }

        static readonly Color CardPaper=new Color32(255,248,228,255), CardInk=new Color32(24,30,46,255),
            GainBack=new Color32(54,150,92,255), PriceBack=new Color32(206,62,62,255), Sea=new Color32(38,110,170,255), Gold=new Color32(255,196,52,255);

        void Back(float x,float y)
        {
            Round(new Rect(x,y,CardWide,CardHigh),Vivid(CardPaper),18);
            Round(new Rect(x+9,y+9,CardWide-18,CardHigh-18),Vivid(Sea),12);
            Round(new Rect(x+18,y+18,CardWide-36,CardHigh-36),new Color(1,1,1,.12f),9);
            Picture(new Rect(-62,-62,124,124),CardArt((int)Perk.Haymaker),Color.white);
        }

        void Front(float x,float y,int id,int own,int rival,int number,float dim)
        {
            var card=Loadout.Cards[id];
            var color=SlotColors[(int)card.Slot];
            Round(new Rect(x,y,CardWide,CardHigh),Vivid(card.Rare?Gold:CardPaper),18);
            Round(new Rect(x+7,y+7,CardWide-14,CardHigh-14),Vivid(CardPaper),12);
            // The poster half.
            Round(new Rect(x+14,y+38,CardWide-28,128),Vivid(color),10);
            var rays=new Rect(-78,y+24,156,156);
            Picture(rays,burstShape,new Color(1,1,1,.22f));
            Picture(new Rect(-60,y+42,120,120),CardArt(id),Color.white);
            Text(new Rect(x+18,y+12,120,22),Loadout.SlotNames[(int)card.Slot],micro,Color.Lerp(color,CardInk,.45f));
            if(card.Rare)
            {
                Round(new Rect(-x-72,y+13,54,19),Vivid(Gold),9);
                Text(new Rect(-x-72,y+13,54,19),"RARE",cardSmall,CardInk);
                // A shine wanders over the foil.
                if(!Calm)
                {
                    float go=Mathf.Repeat(Time.unscaledTime*.42f+number*.3f,1.6f);
                    if(go<1) Round(new Rect(x+14+(CardWide-54)*go,y+38,26,128),new Color(1,1,1,.24f*Mathf.Sin(go*Mathf.PI)),4);
                }
            }
            Text(new Rect(x+8,y+169,CardWide-16,32),card.Name,cardName,CardInk);
            var (gain,price)=Loadout.Describe(id);
            Strip(new Rect(x+14,y+203,CardWide-28,52),gain,GainBack,"+");
            Strip(new Rect(x+14,y+259,CardWide-28,46),price,PriceBack,"\u2212");
            int partner=Loadout.Partner(id,own), target=Loadout.Target(id,rival), old=Loadout.InSlot(own,card.Slot);
            string tag=old>=0 && old!=id?"REPLACES "+Loadout.Cards[old].Name:target>=0?"BEATS "+Loadout.Cards[target].Name:partner>=0?"FITS "+Loadout.Cards[partner].Name:"";
            tag=tag.ToUpperInvariant();
            Text(new Rect(x+42,y+309,CardWide-54,24),tag,Fit(tag,cardSmall,cardTiny,CardWide-54,24),old>=0 && old!=id?PriceBack:GainBack);
            Round(new Rect(x+13,y+308,26,26),Vivid(CardInk),13);
            Text(new Rect(x+13,y+308,26,26),(number+1).ToString(),smallCenter,Paper);
            if(dim>.01f) Round(new Rect(x,y,CardWide,CardHigh),new Color(.02f,.06f,.13f,dim),18);
        }

        // The smaller letters when the text would not fit.
        readonly GUIContent measured=new GUIContent();
        GUIStyle Fit(string text,GUIStyle big,GUIStyle small,float width,float height)
        {
            measured.text=text;
            return (big.wordWrap?big.CalcHeight(measured,width)>height:big.CalcSize(measured).x>width)?small:big;
        }

        void Strip(Rect box,string text,Color back,string sign)
        {
            Round(box,Vivid(back),9);
            Text(new Rect(box.x+4,box.y,20,box.height),sign,centerStyle,Paper);
            Text(new Rect(box.x+22,box.y,box.width-28,box.height),text,Fit(text,cardLine,cardLess,box.width-28,box.height),Paper);
        }

        void CardRow(float x,float y,int who,string label)
        {
            Text(new Rect(x,y-19,240,16),label,micro,who==0?Blue:Red);
            for(int s=0;s<Loadout.Slots;s++)
            {
                int id=Loadout.InSlot(view[who].Cards,(Slot)s);
                var box=new Rect(x+s*109,y,105,58);
                Round(box,Panel,10);
                Round(new Rect(box.x,box.y,box.width,4),Vivid(SlotColors[s]),2);
                if(id<0) { Text(box,Loadout.SlotNames[s],cardSmall,new Color(Muted.r,Muted.g,Muted.b,.45f)); continue; }
                Picture(new Rect(box.center.x-17,box.y+5,34,34),CardArt(id),Color.white);
                Text(new Rect(box.x+2,box.y+39,box.width-4,16),Loadout.Cards[id].Name,cardTiny,Paper);
            }
        }
        GUIStyle cardTiny => tinyStyle ??= Style(10,FontStyle.Bold,TextAnchor.MiddleCenter);
        GUIStyle tinyStyle;

        // Small cards during the fight. One jumps each time it does something, on both screens.
        void CardIcons(float x,float y,int who,float size)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var p=view[who];
            int shownCards=0;
            for(int s=0;s<Loadout.Slots;s++)
            {
                int id=Loadout.InSlot(p.Cards,(Slot)s);
                if(id<0) continue;
                float pop=Mathf.Clamp01(1-(Time.unscaledTime-workedAt[who*4+s])/.45f);
                float grow=Calm?0:Mathf.Sin(pop*Mathf.PI)*size*.34f;
                var box=new Rect(x+shownCards*(size+5)-grow*.5f,y-grow*.5f,size+grow,size+grow);
                shownCards++;
                bool idle=(Perk)id==Perk.NotDead && p.Spared || (Perk)id<=Perk.Hook && p.Gear==Kit.Glove;
                bool ready=(Perk)id==Perk.RopeRocket && p.Armed>0 || (Perk)id==Perk.Payback && p.GuardCount>0 || (Perk)id==Perk.Cornered && p.Desperate;
                Round(new Rect(box.x-2,box.y-2,box.width+4,box.height+4),Vivid(pop>0 || ready?Paper:SlotColors[s]),9);
                Round(box,Vivid(Color.Lerp(CardInk,SlotColors[s],pop)),8);
                Picture(new Rect(box.x+2,box.y+2,box.width-4,box.height-4),CardArt(id),idle?new Color(1,1,1,.25f):Color.white);
            }
        }

        void FightCards(float center,float h)
        {
            // With the mouse free the pause line is drawn there.
            if(!freePointer) CardIcons(16+HudWidth+12,h-16-42,LocalIndex,40);
            int foe=1-LocalIndex, count=0;
            for(int s=0;s<Loadout.Slots;s++) if(Loadout.InSlot(view[foe].Cards,(Slot)s)>=0) count++;
            if(count>0) CardIcons(foe==1?center+162:center-157-count*37,31,foe,32);
        }
    }
}
