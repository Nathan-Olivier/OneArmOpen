using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OneArmOpen
{
    internal enum Act { Forward, Back, Left, Right, Punch, Heavy, Guard, Grab, Drop, GetUp, Sprint, Dodge }

    // Which key does what. Two styles, each with its own keys. Only this computer knows them:
    // the host receives moves, never keys.
    public sealed partial class RingGame
    {
        const int Acts=12, MouseCode=1000;
        static readonly string[] ActNames={"Forward","Back","Left","Right","Punch","Heavy punch","Guard","Grab, throw","Let go, drop","Get up","Sprint","Quick step"};
        // Easy: one button for every light punch, one for the heavy one. Classic: the direction picks the punch.
        bool easy=true;
        // Two places for each action. The second one is a spare and may be empty.
        readonly int[] keys=new int[Acts*2];

        static int[] DefaultKeys(bool easy) => new[]
        {
            (int)Key.W,(int)Key.UpArrow, (int)Key.S,(int)Key.DownArrow, (int)Key.A,0, (int)Key.D,0,
            MouseCode,0,
            easy?MouseCode+1:(int)Key.F, easy?(int)Key.F:0,
            (int)Key.C,MouseCode+3,
            (int)Key.E, easy?0:MouseCode+1,
            (int)Key.Q,0, (int)Key.Space,0,
            (int)Key.LeftShift,(int)Key.RightShift, (int)Key.Space,0
        };

        static bool Usable(int code) => code>=MouseCode && code<MouseCode+5
            || code>0 && code<MouseCode && System.Enum.IsDefined(typeof(Key),(Key)code) && code!=(int)Key.Escape && code!=(int)Key.F1 && code!=(int)Key.F3;

        string KeyStore => easy?"controls.easy":"controls.classic";
        void LoadControls()
        {
            easy=PlayerPrefs.GetInt("controls.style",0)==0;
            LoadKeys();
        }
        void LoadKeys()
        {
            var plain=DefaultKeys(easy);
            var saved=PlayerPrefs.GetString(KeyStore,"").Split(',');
            bool whole=saved.Length==keys.Length;
            for(int i=0;i<keys.Length && whole;i++)
                whole=int.TryParse(saved[i],out keys[i]) && (Usable(keys[i]) || keys[i]==0 && i%2==1);
            if(!whole) System.Array.Copy(plain,keys,keys.Length);
            ListControls();
        }
        void SetStyle(bool simple)
        {
            easy=simple;
            powerHeld=false;
            PlayerPrefs.SetInt("controls.style",simple?0:1);
            LoadKeys();
        }
        void ResetKeys()
        {
            PlayerPrefs.DeleteKey(KeyStore);
            LoadKeys();
        }

        // Getting up happens on the floor, where only grabbing and letting go work too.
        static bool Clash(Act a,Act b) => a!=b && (a!=Act.GetUp && b!=Act.GetUp
            || (a==Act.GetUp?b:a) is Act.Grab or Act.Drop);

        bool Taken(Act act,int code)
        {
            for(int i=0;i<keys.Length;i++) if(keys[i]==code && Clash(act,(Act)(i/2))) return true;
            return false;
        }
        int FreeKey(Act act)
        {
            int usual=DefaultKeys(easy)[(int)act*2];
            if(!Taken(act,usual)) return usual;
            for(int code=(int)Key.A;code<=(int)Key.Z;code++) if(!Taken(act,code)) return code;
            return usual;
        }

        // The new key leaves its old action, which takes over the key that became free.
        void SetKey(Act act,int code)
        {
            if(!Usable(code)) return;
            int at=(int)act*2, old=keys[at];
            Act? moved=null;
            for(int i=0;i<keys.Length;i++)
            {
                if(keys[i]!=code || !Clash(act,(Act)(i/2))) continue;
                if(i%2==1) keys[i]=0;
                else if(keys[i+1]!=0) { keys[i]=keys[i+1]; keys[i+1]=0; }
                else { keys[i]=old; moved=(Act)(i/2); }
            }
            if(keys[at+1]==code) keys[at+1]=0;
            keys[at]=code;
            // Get up may share its key with a punch, so the key it gives away can still be taken.
            if(moved.HasValue && Taken(moved.Value,old)) keys[(int)moved.Value*2]=FreeKey(moved.Value);
            PlayerPrefs.SetString(KeyStore,string.Join(",",keys));
            ListControls();
        }

        static ButtonControl Control(int code)
        {
            if(code<=0) return null;
            if(code<MouseCode) return Keyboard.current?[(Key)code];
            var mouse=Mouse.current;
            if(mouse==null) return null;
            return (code-MouseCode) switch { 0=>mouse.leftButton, 1=>mouse.rightButton, 2=>mouse.middleButton, 3=>mouse.backButton, _=>mouse.forwardButton };
        }
        bool Held(Act act) => Control(keys[(int)act*2])?.isPressed==true || Control(keys[(int)act*2+1])?.isPressed==true;
        bool Pressed(Act act) => Control(keys[(int)act*2])?.wasPressedThisFrame==true || Control(keys[(int)act*2+1])?.wasPressedThisFrame==true;

        static string KeyName(int code)
        {
            if(code<=0) return "";
            if(code>=MouseCode) return (code-MouseCode) switch { 0=>"LEFT CLICK", 1=>"RIGHT CLICK", 2=>"MIDDLE CLICK", 3=>"MOUSE 4", _=>"MOUSE 5" };
            switch((Key)code)
            {
                case Key.LeftShift: return "SHIFT";
                case Key.RightShift: return "RIGHT SHIFT";
                case Key.LeftCtrl: return "CTRL";
                case Key.LeftAlt: return "ALT";
                case Key.UpArrow: return "UP";
                case Key.DownArrow: return "DOWN";
                case Key.LeftArrow: return "LEFT";
                case Key.RightArrow: return "RIGHT";
                case Key.Space: return "SPACE";
            }
            // The letter printed on this keyboard, which can differ from the position W, A, S, D.
            string name=Keyboard.current?[(Key)code].displayName;
            return string.IsNullOrWhiteSpace(name)?((Key)code).ToString().ToUpperInvariant():name.ToUpperInvariant();
        }
        string KeyOf(Act act) => KeyName(keys[(int)act*2]);
        string KeysOf(Act act)
        {
            string spare=act==Act.Sprint?"":KeyName(keys[(int)act*2+1]);
            return KeyOf(act)+(spare.Length>0?" or "+spare:"");
        }
        // Short enough for a key cap.
        string CapOf(Act act) => KeyOf(act) switch { "LEFT CLICK"=>"LMB", "RIGHT CLICK"=>"RMB", "MIDDLE CLICK"=>"MMB", var name=>name };

        string[] ControlKeys={}, ControlUses={};
        string controlLine="", dropHint="", throwHint="", holdHint="", edgeHint="", railHint="", floorHint="", linkHook="", linkUpper="", linkJab="";
        void ListControls()
        {
            string punch=KeyOf(Act.Punch), go=KeyOf(Act.Forward), drop=KeyOf(Act.Drop), grab=KeyOf(Act.Grab);
            var list=new List<(string key,string use)>();
            if(easy)
            {
                list.Add((punch,"Punch, again for a combo"));
                list.Add((KeyOf(Act.Sprint)+" + punch","Running punch"));
            }
            else
            {
                list.Add((punch,"Jab"));
                list.Add((go+" + punch","Straight, running"));
                list.Add((KeyOf(Act.Left)+" or "+KeyOf(Act.Right)+" + punch","Hook"));
                list.Add((KeyOf(Act.Back)+" + punch","Uppercut"));
            }
            list.Add((KeysOf(Act.Heavy),easy?"Heavy punch, hold to charge":"Overhand, hold to charge"));
            list.Add((KeysOf(Act.Guard),"Guard"));
            list.Add((KeysOf(Act.Sprint),"Sprint, run into the rival"));
            list.Add((KeyOf(Act.Dodge),"Quick step"));
            list.Add((KeysOf(Act.Grab),"Grab, again to throw"));
            list.Add((drop,"Let go, drop item"));
            list.Add((KeyOf(Act.GetUp),holdRecover?"Hold to get up":"Tap to get up"));
            list.Add(("ESC","Pause, options"));
            list.Add(("F1","Keep this list"));
            ControlKeys=list.ConvertAll(l=>l.key).ToArray();
            ControlUses=list.ConvertAll(l=>l.use).ToArray();
            controlLine=easy
                ?$"{punch}  Punch, combo     {KeyOf(Act.Heavy)}  Heavy     {KeyOf(Act.Sprint)}  Sprint     {KeyOf(Act.Dodge)}  Quick step     {KeyOf(Act.Guard)}  Guard     {grab}  Grab, throw     ESC  Options"
                :$"{punch}  Jab     + {go}  Straight     + {KeyOf(Act.Left)} {KeyOf(Act.Right)}  Hook     + {KeyOf(Act.Back)}  Uppercut     {KeyOf(Act.Heavy)}  Overhand     {KeyOf(Act.Sprint)}  Sprint     {KeyOf(Act.Dodge)}  Step     {KeyOf(Act.Guard)}  Guard     {grab}  Grab";
            dropHint="   /   "+drop+"  DROP";
            throwHint="HOLDING   /   TURN, "+(easy?punch:drop)+"  THROW";
            holdHint="HOLDING ON   /   "+drop+"  LET GO";
            edgeHint=drop+"  DROP ITEM    /    "+grab+"  GRAB";
            railHint="STEP IN  /  "+grab+"  GRAB RAIL OR ROPE";
            floorHint=grab+"  GRAB A RAIL OR ROPE";
            linkJab=punch+"  AGAIN";
            linkHook=easy?punch+"  AGAIN":go+"   STRAIGHT    /    "+KeyOf(Act.Left)+" "+KeyOf(Act.Right)+"   HOOK";
            linkUpper=easy?punch+"  AGAIN":KeyOf(Act.Back)+" + PUNCH    UPPERCUT";
            for(int i=0;i<gearLines.Length;i++) gearLines[i]=Loadout.Equipment[i].ToUpperInvariant()+dropHint;
        }
        readonly string[] gearLines=new string[Loadout.Equipment.Length];

        // What a plain punch click would do now.
        RingMatch.Move PunchNow => easy?RingMatch.Move.Auto:PunchInput(localMove);
    }
}
