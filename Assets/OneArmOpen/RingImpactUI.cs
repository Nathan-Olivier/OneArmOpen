using UnityEngine;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        GUIStyle micro, digits;
        static readonly Color Amber=new Color32(255,194,78,255);
        static readonly Color Mint=new Color32(99,230,178,255);
        static readonly Color Rail=new Color32(42,60,76,255);
        static Color Vital(int damage) => damage<50?Color.Lerp(Mint,Amber,damage/50f):Color.Lerp(Amber,Red,(damage-50)/40f);
        int shake=2;
        bool injuryMotion=true;
        void LoadMotion()
        {
            shake=Mathf.Clamp(PlayerPrefs.GetInt("impact.shake",2),0,3);
            injuryMotion=PlayerPrefs.GetInt("impact.sway",1)!=0;
            showControls=PlayerPrefs.GetInt("hud.controls",0)!=0;
        }
        void MatchOptions(float x,float y)
        {
            if(Button(new Rect(x,y,191,32),"Map  /  "+Loadout.Arenas[(int)selectedMap],Ink,Blue))
                selectedMap=(Arena)(((int)selectedMap+1)%4);
            if(Button(new Rect(x+196,y,168,32),upgrades?"Cards  /  On":"Cards  /  Off",Ink,upgrades?Lime:Paper))
                upgrades=!upgrades;
        }

        // Map, round and upgrades. Only between fights and in the pause menu.
        void RoundInfo()
        {
            var p=view[LocalIndex];
            Round(new Rect(16,16,190,58),Panel,12);
            Text(new Rect(28,21,170,20),Loadout.Arenas[(int)arena]+"   /   R"+round,smallStyle,Muted);
            Text(new Rect(28,42,170,26),Loadout.Equipment[(int)p.Gear],labelStyle,Lime);
            float y=79;
            for(int s=0;s<Loadout.Slots;s++)
            {
                int card=Loadout.InSlot(p.Cards,(Slot)s);
                if(card<0) continue;
                Round(new Rect(16,y,190,22),Panel,9);
                Text(new Rect(28,y,170,22),Loadout.Cards[card].Name,smallStyle,SlotColors[s]);
                y+=24;
            }
        }
    }
}
