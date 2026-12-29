using UnityEngine;
using UnityEngine.InputSystem;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        // IMGUI draws only. The project uses the new Input System exclusively,
        // so every control gets its presses, pointer and text from this driver.
        enum Field { None, Code, Address, Port }
        Field editing;
        Keyboard textDevice;
        Vector2 pointer, pressAt;
        bool pressed, released, replaceText;
        int clickFrame = -1;

        void UnbindText()
        {
            if(textDevice!=null) textDevice.onTextInput-=TextInput;
            textDevice=null;
            editing=Field.None;
        }

        void MenuInput()
        {
            if (textDevice!=Keyboard.current)
            {
                UnbindText();
                textDevice=Keyboard.current;
                if(textDevice!=null) textDevice.onTextInput+=TextInput;
            }
            var mouse=Mouse.current;
            released=false;
            if (!Application.isFocused || (InRing && !freePointer) || mouse==null)
            {
                pressed=false;
                editing=Field.None;
                pointer=Vector2.one*-1000;
                return;
            }
            Vector2 pos=mouse.position.ReadValue();
            pointer=new Vector2(pos.x,Screen.height-pos.y)/UiScale;
            if(mouse.leftButton.wasPressedThisFrame)
            {
                pressAt=pointer;
                pressed=true;
                editing=Field.None;
            }
            if(mouse.leftButton.wasReleasedThisFrame && pressed)
            {
                pressed=false;
                released=true;
                clickFrame=Time.frameCount;
            }
            if(editing==Field.None || textDevice==null) return;
            bool command=textDevice.ctrlKey.isPressed || textDevice.leftMetaKey.isPressed || textDevice.rightMetaKey.isPressed;
            if(command && textDevice.vKey.wasPressedThisFrame)
            {
                replaceText=true;
                foreach(char c in GUIUtility.systemCopyBuffer.Trim()) TextInput(c);
            }
            if(command && textDevice.aKey.wasPressedThisFrame) replaceText=true;
            if(textDevice.backspaceKey.wasPressedThisFrame || textDevice.deleteKey.wasPressedThisFrame)
            {
                string s=Entry;
                Entry=replaceText || s.Length==0 ? "" : s.Substring(0,s.Length-1);
                replaceText=false;
            }
            if(textDevice.enterKey.wasPressedThisFrame || textDevice.numpadEnterKey.wasPressedThisFrame)
            {
                bool code=editing==Field.Code;
                editing=Field.None;
                if(code) StartRelay(false); else StartSession(false);
            }
        }

        string Entry
        {
            get => editing==Field.Code ? joinCode : editing==Field.Address ? address : portText;
            set
            {
                if(editing==Field.Code) joinCode=value;
                else if(editing==Field.Address) address=value;
                else if(editing==Field.Port) portText=value;
            }
        }

        void TextInput(char key)
        {
            if (editing==Field.None || phase!=RingMatch.Stage.Waiting || relayBusy || network.IsListening) return;
            char c=char.ToUpperInvariant(key);
            if(!(c>='0' && c<='9') && !(editing==Field.Code && c>='A' && c<='Z') && !(editing==Field.Address && c=='.')) return;
            int max=editing==Field.Code ? 12 : editing==Field.Address ? 15 : 5;
            if(replaceText) Entry="";
            replaceText=false;
            if(Entry.Length<max) Entry+=c;
        }

        bool Click(Rect rect)
        {
            if (!released || clickFrame!=Time.frameCount || Event.current.type!=EventType.Repaint
                || !rect.Contains(pressAt) || !rect.Contains(pointer)) return false;
            released=false;
            return true;
        }

        void InputField(Rect rect, Field field, string value)
        {
            if(Click(rect))
            {
                editing=field;
                replaceText=true;
            }
            Round(rect,Vivid(editing==field ? Lime : Muted),9);
            Round(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),Vivid(Ink),7);
            string caret=editing==field && Mathf.Repeat(Time.unscaledTime,1)<.58f ? "|" : "";
            Text(rect,value+caret,fieldStyle,editing==field && replaceText ? Blue : Paper);
        }

        bool Button(Rect rect,string text,Color fill,Color color)
        {
            var face=rect;
            if(rect.Contains(pointer))
            {
                fill=pressed ? Color.Lerp(fill,Ink,.23f) : Color.Lerp(fill,Paper,.17f);
                // A little bigger under the mouse, pushed in while held.
                float grow=pressed?-1.5f:1.5f;
                face=new Rect(rect.x-grow,rect.y-grow,rect.width+grow*2,rect.height+grow*2);
            }
            Round(face,Vivid(fill),9);
            Text(rect,text,buttonStyle,color);
            return Click(rect);
        }
    }
}
