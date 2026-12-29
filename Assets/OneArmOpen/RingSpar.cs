using UnityEngine;

namespace OneArmOpen
{
    // The practice opponent. It presses the same buttons as a player and follows the same rules:
    // it sprints in, throws combos, loads a heavy punch when you are dazed, blocks, steps aside and grabs.
    public sealed partial class RingGame
    {
        int botCombo;
        // On its way at a sprint, and whether it means to run you over or to punch on arrival.
        bool botRun, botRam;
        float botCharge, botGuard, botStrafe=1, botTurn;

        // Cards this opponent knows how to use, the best first. It thinks for a moment, like a person.
        static readonly Perk[] BotLikes={Perk.Glass,Perk.Bulldozer,Perk.Hammer,Perk.Vampire,Perk.Spring,Perk.Concrete,Perk.Bouncy,Perk.Feather,
            Perk.NotDead,Perk.Jack,Perk.DrumRoll,Perk.Payback,Perk.SlipStep};
        void SparPick()
        {
            var bot=match.Players[1];
            if(bot.Choice!=RingMatch.Choosing || match.Timer>CombatRules.Now.chooseUpgrade-1.6f) return;
            int best=-1, rank=99;
            for(int i=0;i<3;i++)
            {
                int at=System.Array.IndexOf(BotLikes,(Perk)bot.Offers[i]);
                if(at<0) continue;
                // Too fast for the narrow bridges.
                if(match.Map==Arena.Roof && (Perk)bot.Offers[i] is (Perk.Bulldozer or Perk.Feather)) continue;
                // It only swaps for something it likes more.
                int old=Loadout.InSlot(bot.Cards,Loadout.Cards[bot.Offers[i]].Slot);
                if(old>=0 && System.Array.IndexOf(BotLikes,(Perk)old) is var had && had>=0 && had<at) continue;
                if(at<rank) { rank=at; best=i; }
            }
            match.Queue(1,best<0?RingMatch.Move.Keep:(RingMatch.Move)((int)RingMatch.Move.First+best));
        }

        void SparFight(RingMatch.Fighter bot,RingMatch.Fighter you,Vector3 delta)
        {
            float far=delta.magnitude, clock=match.Clock;
            botDelay-=RingMatch.Step;
            botGuard-=RingMatch.Step;
            botTurn-=RingMatch.Step;
            if(botTurn<=0) { botTurn=Random.Range(.5f,1.4f); botStrafe=Random.value<.5f?-1:1; }
            bot.SprintHeld=bot.GuardHeld=false;

            var centre=Vector3.ProjectOnPlane(-bot.Position,Vector3.up);
            Vector2 Towards(Vector3 way) => new Vector2(Vector3.Dot(way.normalized,Vector3.Cross(Vector3.up,bot.Facing)),Vector3.Dot(way.normalized,bot.Facing));
            // Away from the edge comes before everything else.
            bool rim=Mathf.Max(Mathf.Abs(bot.Position.x),Mathf.Abs(bot.Position.z))>RingMatch.Edge-.8f;
            if(rim || match.Map==Arena.Roof && Mathf.Abs(bot.Position.z)>1.12f)
            {
                bot.Input=Towards(centre);
                botCharge=0;
                if(rim)
                {
                    if(bot.Teeter>0 && bot.Grip==0) match.Queue(1,RingMatch.Move.Grip);
                    return;
                }
            }
            else bot.Input=Vector2.ClampMagnitude(new Vector2(botStrafe*.6f,far>1.5f?.9f:far<1.05f?-.35f:.1f),1);

            // Give a floored player room to get up.
            if(you.Floored)
            {
                botRun=false;
                // On the rooftop the way back to the middle still comes first.
                if(match.Map!=Arena.Roof || Mathf.Abs(bot.Position.z)<=1.12f) bot.Input=new Vector2(botStrafe*.4f,far<2.4f?-.6f:0);
                botCharge=0;
                if(bot.Charge>0) match.Queue(1,RingMatch.Move.Cancel);
                if(bot.Grip!=0) match.Queue(1,RingMatch.Move.Release);
                return;
            }
            // A held rival is turned towards the nearest edge and thrown.
            if(bot.Grip==1)
            {
                bot.Input=new Vector2(botStrafe,.6f);
                if(bot.Hold>.45f) match.Queue(1,RingMatch.Move.Release);
                return;
            }
            if(bot.Grip!=0) { match.Queue(1,RingMatch.Move.Release); return; }

            if(botCharge>0)
            {
                botCharge-=RingMatch.Step;
                if(bot.Charge<=0) botCharge=0;
                else if(botCharge<=0 || far<1.7f && bot.Charge>RingMatch.LoadThreshold)
                {
                    match.Queue(1,RingMatch.Move.PowerUp);
                    botCharge=0;
                    botDelay=.6f;
                }
                return;
            }
            // Sometimes it sees your punch coming.
            bool danger=you.Swing>RingMatch.SwingLength*.7f && far<2.2f || you.Charge>.25f && far<2.4f;
            if(danger && botGuard<-.5f && bot.Swing<=0)
            {
                float choice=Random.value;
                botGuard=choice<.3f?.4f:-.1f;
                if(choice>.86f)
                {
                    bot.Input=new Vector2(botStrafe,-.3f);
                    match.Queue(1,RingMatch.Move.Dash);
                    return;
                }
            }
            if(botGuard>0 && bot.Energy>bot.MaxStamina*.2f) { bot.GuardHeld=true; return; }

            float breath=bot.Energy/bot.MaxStamina;
            // Never on the narrow rooftop: there every step has to be aimed.
            if(!botRun && far>3 && breath>.35f && bot.Recover<=0 && match.Map!=Arena.Roof) { botRun=true; botRam=Random.value<.35f; }
            // Too slow for a ram and already at arm's length: stop running and fight.
            else if(botRun && botRam && far<1.2f && Vector3.Dot(bot.Velocity-you.Velocity,delta.normalized)<CombatRules.Now.ramSpeed) botRun=false;
            else if(botRun && (far<.9f || breath<.06f || bot.Recover>0 || bot.Grip!=0 || match.Map==Arena.Roof)) botRun=false;
            if(botRun)
            {
                bot.SprintHeld=true;
                bot.Input=new Vector2(0,1);
            }
            if(botCombo>0 && bot.Swing<=0 && bot.Link<=0) botCombo=0;
            // The next click of a combo comes while the last punch is still out.
            if(botCombo>0 && bot.Outcome==Result.Clean && bot.Link>0 && bot.Link<RingMatch.LinkTime-.14f)
            {
                match.Queue(1,RingMatch.Move.Auto);
                if(--botCombo==0) botDelay=Random.Range(.5f,.95f);
                return;
            }
            if(botDelay>0 || bot.Swing>0 || breath<.16f) return;
            if(botRun && botRam) return;
            if(bot.Sprinting && far<2.4f) { match.Queue(1,RingMatch.Move.Auto); botRun=false; botDelay=Random.Range(.5f,.9f); return; }
            if(far>2.05f) return;
            float roll=Random.value;
            if(you.State==Footing.Staggered && breath>.4f || roll<.14f)
            {
                match.Queue(1,RingMatch.Move.PowerDown);
                botCharge=Random.Range(.3f,.6f);
            }
            else if(roll<.24f && far<1.5f) { match.Queue(1,RingMatch.Move.Grip); botDelay=.7f; }
            else if(RingMatch.InReach(bot,you))
            {
                match.Queue(1,roll<.62f?RingMatch.Move.Auto:roll<.84f?RingMatch.Move.Punch:RingMatch.Move.Hook);
                botCombo=roll<.62f?Random.Range(0,3):0;
                botDelay=Random.Range(.45f,.9f);
            }
        }
    }
}
