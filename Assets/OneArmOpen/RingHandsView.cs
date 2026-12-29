using UnityEngine;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        bool powerHeld, lastSentSprint;
        float guardLock;
        int actionSequence, lastGuestAction;
        PunchKind previewKind;
        // The glove stays cocked until the host answers. A slower line needs a longer wait.
        float PreviewHold => hosting || foreseeing?.19f:Mathf.Clamp((pingMs+jitterMs)*.001f+.12f,.19f,.6f);

        static RingMatch.Move PunchInput(Vector2 move)
        {
            if(Mathf.Abs(move.x)>.5f)return RingMatch.Move.Hook;
            if(move.y<-.5f)return RingMatch.Move.Uppercut;
            return move.y>.5f?RingMatch.Move.Punch:RingMatch.Move.Jab;
        }

        void CancelPower()
        {
            if(powerHeld && phase==RingMatch.Stage.Fighting) SendAction(RingMatch.Move.Cancel);
            powerHeld=false;
        }

        void ReadHands()
        {
            if(Pressed(Act.Drop))
            {
                powerHeld=false;
                SendAction(RingMatch.Move.Release);
                return;
            }
            if(Pressed(Act.Grab))
            {
                powerHeld=false;
                SendAction(RingMatch.Move.Grip);
                return;
            }
            if(easy && Pressed(Act.Punch) && ThrowClick()) return;
            // The key that gets you up is the same one: its last press must not become a quick step.
            if(Pressed(Act.Dodge) && Time.unscaledTime>=recoverLock)
            {
                powerHeld=false;
                SendAction(RingMatch.Move.Dash);
                return;
            }
            // Some cards take the guard away. Then the key must not cancel a punch either.
            if(localGuard && Mine.CanGuard)
            {
                CancelPower();
                if(!Pressed(Act.Punch)) return;
                // A punch drops the guard by itself. Holding the key raises it again afterwards.
                // While the arm is still busy the click has to survive that long too.
                float busy=Mine.Swing>0?Mine.Swing/Mathf.Max(.1f,Mine.SwingSpeed):0;
                guardLock=Time.unscaledTime+.3f+Mathf.Min(CombatRules.Now.clickMemory,Mathf.Max(busy,Mine.Recover));
                localGuard=false;
            }
            // The last recovery press must not start an overhand.
            if(!powerHeld && Time.unscaledTime>=recoverLock && Pressed(Act.Heavy))
            {
                powerHeld=true;
                powerAsked=Time.unscaledTime;
                SendAction(RingMatch.Move.PowerDown);
            }
            if(powerHeld)
            {
                var me=Mine;
                if(!Held(Act.Heavy))
                {
                    powerHeld=false;
                    SendAction(RingMatch.Move.PowerUp);
                }
                // Pressed while the arm was still busy: load up as soon as it is free.
                else if(easy && me.Charge<=0 && me.Swing<=0 && me.ReadyHand && me.Energy>=me.Price(PunchKind.Overhand)
                    && Time.unscaledTime-powerAsked>PreviewHold)
                {
                    powerAsked=Time.unscaledTime;
                    SendAction(RingMatch.Move.PowerDown);
                }
            }
            else if(Pressed(Act.Punch)) SendAction(PunchNow);
        }
        float powerAsked;

        // While holding the rival, the easy punch throws. Only the host knows whether the hand still holds,
        // so the click never asks for a grab. Two quick clicks are a throw and a punch.
        bool ThrowClick()
        {
            if(view[LocalIndex].Grip!=1) return false;
            powerHeld=false;
            SendAction(RingMatch.Move.Auto);
            return true;
        }

        void Preview(RingMatch.Move move)
        {
            if(!RingMatch.IsStrike(move) || phase!=RingMatch.Stage.Fighting)return;
            var me=Mine;
            // This click is a throw.
            if(move==RingMatch.Move.Auto && me.Grip==1) return;
            me.Input=localMove;
            var kind=me.Select(move);
            if(me.ReadyHand && me.Swing<=0 && !localGuard && me.Energy>=me.Price(kind))
            {
                previewKind=kind;
                previewStart=Time.unscaledTime;
            }
            else if(!me.Floored && me.Energy<me.Price(kind)) breathFlash=1;
        }

        void HandsMeter(RingMatch.Fighter me,float center,float h)
        {
            bool loading=me.Charge>0;
            if(!loading && (me.Link<=0 || me.Link>RingMatch.LinkTime-.12f))return;
            float value=loading?Mathf.Clamp01(me.Charge/me.FullCharge):me.Link/RingMatch.LinkTime;
            bool heavy=me.Charge>=RingMatch.LoadThreshold;
            // A Haymaker is ready only when it does what its card says.
            bool ready=heavy && (!me.Has(Perk.Haymaker) || Mathf.InverseLerp(RingMatch.LoadThreshold,me.FullCharge,me.Charge)>=CombatRules.Now.cards.haymakerFloors);
            string label=loading?(heavy?(me.Energy<me.Price(PunchKind.Charged)?"LOW STAMINA":ready?"RELEASE   /   CHARGED":"HOLD FOR MORE POWER"):easy?"HOLD FOR MORE POWER":"RELEASE   /   OVERHAND")
                       :me.Kind==PunchKind.Hook?linkUpper:me.Kind==PunchKind.Uppercut?linkJab:linkHook;
            var rect=new Rect(center-161,h*.5f+64,322,29);
            Round(rect,Panel,12);
            Text(rect,label,Fitting(label,centerStyle,rect.width),Paper);
            Level(new Rect(rect.x+12,rect.yMax-4,rect.width-24,3),value,ready?Red:Lime,1.5f);
        }
    }
}
