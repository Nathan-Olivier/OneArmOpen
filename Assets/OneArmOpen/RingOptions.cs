using UnityEngine;
using UnityEngine.InputSystem;

namespace OneArmOpen
{
    // The options menu: from the lobby, and from the pause menu during a match. Everything here belongs to
    // this computer. Nothing in it changes the fight.
    public sealed partial class RingGame
    {
        bool optionsOpen, optionsInLobby;
        int optionsTab, asking=-1, closedFrame=-1;
        float keyAskedAt;
        Rect askSpot;
        // Degrees across a 16:9 screen, the way most games count it.
        const float WideLeast=80, WideMost=125, WideUsual=108;
        float wideView=WideUsual, mouseSpeed=1;
        bool invertLook, shortIntro, smoothSync=true;

        void LoadOptions()
        {
            wideView=Mathf.Clamp(PlayerPrefs.GetFloat("view.wide",WideUsual),WideLeast,WideMost);
            mouseSpeed=Mathf.Clamp(PlayerPrefs.GetFloat("mouse.speed",1),.2f,3);
            invertLook=PlayerPrefs.GetInt("mouse.invert",0)!=0;
            shortIntro=PlayerPrefs.GetInt("intro.short",0)!=0;
            smoothSync=PlayerPrefs.GetInt("screen.sync",1)!=0;
            ApplySync();
            LoadControls();
        }
        void ApplySync()
        {
            QualitySettings.vSyncCount=smoothSync?1:0;
            // Without it, more pictures than this only heat the computer.
            Application.targetFrameRate=smoothSync?-1:240;
        }
        float TallView => 2*Mathf.Atan(Mathf.Tan(wideView*.5f*Mathf.Deg2Rad)*9/16)*Mathf.Rad2Deg;

        void OpenOptions()
        {
            optionsOpen=true;
            optionsInLobby=phase==RingMatch.Stage.Waiting;
            asking=-1;
            editing=Field.None;
        }
        void CloseOptions()
        {
            optionsOpen=false;
            asking=-1;
            PlayerPrefs.Save();
        }

        // Runs before the fight controls, so the key that closes the menu does nothing else.
        void OptionsInput()
        {
            if(!optionsOpen)
            {
                bool idle=phase==RingMatch.Stage.Waiting || phase==RingMatch.Stage.MatchOver;
                if(idle && Application.isFocused && Keyboard.current?.escapeKey.wasPressedThisFrame==true) OpenOptions();
                return;
            }
            // A match that starts, a card to pick or the way back to the lobby come first.
            if(phase==RingMatch.Stage.Draft || InRing && !wasInRing || optionsInLobby!=(phase==RingMatch.Stage.Waiting)) { CloseOptions(); return; }
            var keyboard=Keyboard.current;
            if(!Application.isFocused) return;
            if(keyboard!=null && keyboard.escapeKey.wasPressedThisFrame)
            {
                closedFrame=Time.frameCount;
                if(asking>=0) asking=-1; else CloseOptions();
                return;
            }
            if(asking<0) return;
            int found=0;
            if(keyboard!=null)
                foreach(var key in keyboard.allKeys)
                    if(key!=null && key.wasPressedThisFrame) { found=(int)key.keyCode; break; }
            for(int i=0;i<5 && found==0;i++) if(Control(MouseCode+i)?.wasPressedThisFrame==true) found=MouseCode+i;
            if(found==0 || !Usable(found)) return;
            // A left click elsewhere in the menu is a click. On the waiting action itself it is the new key.
            if(found==MouseCode && !askSpot.Contains(pointer)) return;
            // The second half of a double click is not an answer.
            if(found==MouseCode && Time.unscaledTime-keyAskedAt<.45f) { pressed=false; return; }
            SetKey((Act)asking,found);
            asking=-1;
            // This press chose a key. It must not also press a button of the menu.
            pressed=false;
        }

        static readonly string[] Tabs={"GAME","CONTROLS","SCREEN"};
        void Options(float w,float h)
        {
            const float width=620, height=560;
            float x=(w-width)*.5f, y=(h-height)*.5f;
            Round(new Rect(x,y,width,height),Panel,18);
            Text(new Rect(x+26,y+16,300,38),"OPTIONS",scoreStyleLeft,Paper);
            for(int i=0;i<Tabs.Length;i++)
                if(Button(new Rect(x+26+i*144,y+66,136,34),Tabs[i],i==optionsTab?Lime:Ink,i==optionsTab?Ink:Paper)) { optionsTab=i; asking=-1; }
            float row=y+118;
            const float step=42;
            void Name(string text) => Text(new Rect(x+30,row,220,34),text,labelStyle,Paper);
            bool Pick(string name,string value,string note="")
            {
                Name(name);
                bool click=Button(new Rect(x+250,row,170,34),value,Ink,Lime);
                Text(new Rect(x+432,row,176,34),note,smallStyle,Muted);
                row+=step;
                return click;
            }
            float Slide(string name,float value,float least,float most,string shownAs)
            {
                Name(name);
                var bar=new Rect(x+250,row+11,250,12);
                var grab=new Rect(bar.x-8,row,bar.width+16,34);
                if(pressed && grab.Contains(pressAt)) value=Mathf.Lerp(least,most,Mathf.InverseLerp(bar.x,bar.xMax,pointer.x));
                float at=Mathf.InverseLerp(least,most,value);
                Round(bar,Rail,6);
                Level(bar,at,Blue,6);
                Round(new Rect(bar.x+bar.width*at-10,row+7,20,20),Paper,10);
                Text(new Rect(x+516,row,84,34),shownAs,labelStyle,Lime);
                row+=step;
                return value;
            }
            if(optionsTab==0)
            {
                float wide=Mathf.Round(Slide("Field of view",wideView,WideLeast,WideMost,Mathf.RoundToInt(wideView)+"°"));
                if(wide!=wideView) { wideView=wide; PlayerPrefs.SetFloat("view.wide",wide); }
                float speed=Mathf.Round(Slide("Mouse speed",mouseSpeed,.2f,3,mouseSpeed.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture))*20)/20;
                if(speed!=mouseSpeed) { mouseSpeed=speed; PlayerPrefs.SetFloat("mouse.speed",speed); }
                if(Pick("Up and down",invertLook?"Inverted":"Normal"))
                    PlayerPrefs.SetInt("mouse.invert",(invertLook=!invertLook)?1:0);
                if(Pick("Shake",shake==0?"Off":shake==1?"Low":shake==2?"Normal":"High",shake==0?"Calmest picture":""))
                    PlayerPrefs.SetInt("impact.shake",shake=(shake+1)%4);
                if(Pick("Injury sway",injuryMotion?"On":"Off"))
                    PlayerPrefs.SetInt("impact.sway",(injuryMotion=!injuryMotion)?1:0);
                if(Pick("Way into the ring",shortIntro?"Short":"Full flight",shortIntro?"For slow computers":""))
                    PlayerPrefs.SetInt("intro.short",(shortIntro=!shortIntro)?1:0);
                if(Pick("Controls on screen",showControls?"Always":"Before a round","F1")) KeepControls(!showControls);
            }
            else if(optionsTab==1)
            {
                if(Pick("Punch style",easy?"Easy":"Classic",easy?"One button does it all":"Direction + click")) { SetStyle(!easy); asking=-1; }
                if(Pick("Get up",holdRecover?"Hold the key":"Tap the key"))
                {
                    PlayerPrefs.SetInt("recover.hold",(holdRecover=!holdRecover)?1:0);
                    ListControls();
                }
                Text(new Rect(x+30,row-3,560,22),asking>=0?"Press a key or mouse button for "+ActNames[asking]+".   ESC  cancel":"Click an action to change its key.",smallStyle,asking>=0?Amber:Muted);
                row+=24;
                for(int i=0;i<Acts;i++)
                {
                    var spot=new Rect(x+30+i%2*284,row+i/2*39,276,34);
                    if(Button(spot,"",asking==i?Amber:Ink,Ink)) { asking=asking==i?-1:i; keyAskedAt=Time.unscaledTime; }
                    if(asking==i) askSpot=spot;
                    Text(new Rect(spot.x+12,spot.y,130,34),ActNames[i],smallStyle,asking==i?Ink:Muted);
                    Text(new Rect(spot.x+140,spot.y,128,34),asking==i?"PRESS A KEY":KeyOf((Act)i),labelStyle,asking==i?Ink:Lime);
                }
                row+=6*39+3;
                if(Button(new Rect(x+30,row,276,32),"Back to the usual keys",Ink,Paper)) { ResetKeys(); asking=-1; }
            }
            else
            {
                if(Pick("Graphics",GraphicsNames[graphics],graphics==0?"For slow computers":""))
                {
                    graphics=(graphics+1)%GraphicsNames.Length;
                    PlayerPrefs.SetInt("graphics.preset",graphics);
                    ApplyGraphics();
                }
                if(Pick("Window",Screen.fullScreen?"Full screen":"Window")) SwitchWindow();
                if(Pick("Smooth picture",smoothSync?"On":"Off",smoothSync?"No torn frames":"Quickest reaction"))
                {
                    PlayerPrefs.SetInt("screen.sync",(smoothSync=!smoothSync)?1:0);
                    ApplySync();
                }
                if(Pick("Connection readout",showMeters?"On":"Off","F3")) ToggleMeters();
            }
            if(Button(new Rect(x+width-206,y+height-56,180,38),"Done",Lime,Ink)) CloseOptions();
            Text(new Rect(x+30,y+height-56,340,38),InRing && !practice?"The match goes on while this is open.":"",smallStyle,Muted);
        }

        static void SwitchWindow()
        {
            if(Screen.fullScreen) Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            else
            {
                var full=Screen.currentResolution;
                Screen.SetResolution(full.width,full.height,FullScreenMode.FullScreenWindow);
            }
        }

        // Escape during a match. In the middle, above the prompt for getting up.
        void PauseMenu(float w,float h)
        {
            float x=w*.5f-130, y=h*.5f-150;
            Round(new Rect(x-14,y-14,288,154),Panel,16);
            if(Button(new Rect(x,y,260,38),"Resume",Lime,Ink)) { freePointer=false; SetPointer(true); }
            if(Button(new Rect(x,y+44,260,38),"Options",Ink,Paper)) OpenOptions();
            if(Button(new Rect(x,y+88,260,38),practice?"End practice":"Leave match",Ink,Red)) Leave();
        }
    }
}
