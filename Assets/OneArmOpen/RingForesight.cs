using UnityEngine;

namespace OneArmOpen
{
    // The guest's look-ahead. It reruns the host's own footwork rules for one fighter
    // from the latest host state, including its own swings. Everything happens on copies:
    // health, hits, grabs, falls and score only ever come from the host.
    internal sealed partial class RingMatch
    {
        // Steps looked ahead since the last host state, and how fast the rival was going in it.
        int looked;
        float rivalPace;

        internal void LoadMotion(Arena map,float clock,Fighter[] source)
        {
            Map=map;
            Clock=clock;
            for(int i=0;i<2;i++) Players[i].CopyMotion(source[i]);
            looked=0;
        }

        internal void Foresee(int who,Vector2 steer,float heading,float elevation,bool guard,bool sprint=false)
        {
            var p=Players[who];
            var rival=Players[1-who];
            Clock+=Step;
            if(looked++==0) rivalPace=Vector3.ProjectOnPlane(rival.Velocity,Vector3.up).magnitude;
            p.Input=steer;
            p.GuardHeld=guard;
            p.SprintHeld=sprint;
            p.Facing=Quaternion.Euler(0,heading,0)*Vector3.forward;
            p.Pitch=elevation;
            // Swings the host has not confirmed yet were put here with Order.
            var move=p.Pending;
            var aim=p.Aim;
            p.Pending=null;
            p.Aim=null;
            p.ActingClick=p.PendingClick;
            if(!p.CanGuard) p.GuardHeld=guard=false;
            p.ProgressStrike(ref move);
            p.RestDelay=Mathf.Max(0,p.RestDelay-Step);
            p.Recover=Mathf.Max(0,p.Recover-Step);
            if(guard) p.Charge=p.Buffer=p.Link=0;
            p.UpdateGuard();
            p.UpdateFeet();
            p.Breathe();
            // The rival's quick step runs out here as it does on the host.
            rival.Dash=Mathf.Max(0,rival.Dash-Step);
            rival.RamRest=Mathf.Max(0,rival.RamRest-Step);
            // Reaching out lowers the guard, whether there is anything to hold or not.
            if(move==Move.Grip && p.FreeGrab && p.Swing<=0 && p.Teeter>=0 && (p.Recover<=0 || p.Teeter>0)) p.LowerGuard();
            // Throwing the hook at nothing leaves you standing there. Near the limit only the host knows.
            if(move==Move.Grip && p.Gear==Kit.Hook && p.Swing<=0 && p.Recover<=0 && p.Teeter>=0
                && (Vector3.Distance(p.Position,rival.Position)>GrabReach(p)+Room || !p.CanHoldRival
                    || Vector3.Dot(p.Facing,(rival.Position-p.Position).normalized)<.2f)
                && !FindAnchor(p.Position+Vector3.up*.93f,CombatRules.Now.hookRailReach,out _))
            {
                p.Recover=Mathf.Max(p.Recover,CombatRules.Now.cards.hookMiss);
                p.Open=Mathf.Max(p.Open,CombatRules.Now.cards.hookMiss);
            }
            bool strikes=move.HasValue && IsStrike(move.Value) && p.ReadyHand && (move!=Move.PowerUp || p.Charge>0);
            if(strikes || move==Move.Dash)
            {
                var facing=p.Facing;
                float pitch=p.Pitch;
                p.TakeAim(aim);
                if(strikes) p.BeginStrike(move.Value,rival);
                else p.StepAndPunch();
                p.Facing=facing;
                p.Pitch=pitch;
            }
            p.Body.AdvanceGait(p);
            Environment(p);
            Drive(p,rival,Charges(p,rival),rival.Velocity);
            // A punch at thin air throws the puncher forward. Like the host, look before anyone moves on.
            if(p.Impact)
            {
                if(rival.Slipping || Misses(p,rival)) p.Missed();
                // A sure hit opens the combo here too. Else the next click would draw a jab where the host throws a hook.
                else if(!rival.Guard && !Misses(p,rival,true))
                {
                    if(p.Continues && p.Depth<p.ComboLength) p.Link=LinkTime;
                    if(p.Gear==Kit.Spring) p.Kickback(false);
                }
            }
            // The rival's next move is unknown, so let its current speed fade.
            var drift=Vector3.ProjectOnPlane(rival.Velocity,Vector3.up);
            rival.Position+=drift*Step;
            rival.Velocity=drift*.9f;
            if(Rams(p,rival))
            {
                bool shield=Shields(rival,p);
                // The rival has to make way here too, or the next steps would stop against somebody who is gone.
                var away=Vector3.ProjectOnPlane(rival.Position-p.Position,Vector3.up).normalized;
                rival.Velocity+=away*(RamPush(rival,Closing(p,rival),p,shield)*rival.PushTaken);
                p.Bounce(shield);
                rival.RamRest=Mathf.Max(rival.RamRest,CombatRules.Now.ramPause);
                // Bulldozer rolls on over the rival, so they have to lie down here too.
                if(!shield && p.Has(Perk.Bulldozer) && !rival.Has(Perk.Concrete) && !rival.Desperate && rival.Immune<=0 && rival.Teeter==0) rival.State=Footing.Downed;
            }
            Separate();
            var before=p.Position;
            float teeter=p.Teeter;
            Integrate(p);
            // Only the host may drop someone off the edge.
            if(teeter>=0 && p.Teeter<0)
            {
                p.Position=before;
                p.Velocity=Vector3.zero;
                p.Teeter=teeter;
                p.Grounded=true;
            }
        }

        // The host's own test for a hit, with some room for what the rival may have done since.
        // Next to nothing for one that stands still. Inside that room only the host knows.
        float Room => Mathf.Min(.35f,.01f+rivalPace*looked*Step*.3f);
        bool Misses(Fighter p,Fighter rival,bool strict=false)
        {
            float room=strict?0:Room;
            var delta=rival.Position-p.Position;
            var flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            float reach=p.Radius+room;
            return Mathf.Abs(delta.y)>=.9f+room || flat.sqrMagnitude>=reach*reach
                || Vector3.Dot(p.StrikeDir,flat.normalized)<=.73f-room/Mathf.Max(.5f,flat.magnitude)
                // The bodies are as they were in the last host state. A slow punch leans the head further
                // before it lands, and a rival on the way up no longer lies where the state had it.
                || !Moving(rival) && rival.Body.Gap(p,rival,out _)>RingBody.Touch+room+(p.Kind switch { PunchKind.Overhand or PunchKind.Charged=>.2f, PunchKind.Hook=>.14f, _=>.08f });
        }

        // Falling, getting up, or close enough to getting up that it may happen before the host answers.
        bool Moving(Fighter rival) => rival.State==Footing.Recovering || rival.State==Footing.Downed &&
            (rival.DownDuration-rival.Down<.5f || rival.Need-rival.Progress<=1+looked*Step/rival.Rules.pressInterval);

        internal sealed partial class Fighter
        {
            // Footwork can be looked ahead only while this fighter is on its feet, holds
            // nothing and has not tipped over the edge. The caller checks the rival's grip.
            internal bool FreeToMove => HP>0 && !Floored && Grip==0 && Teeter>=0 && State!=Footing.Eliminated;

            internal void TakeAim(Vector2? aim)
            {
                if(!aim.HasValue) return;
                Facing=Quaternion.Euler(0,aim.Value.x,0)*Vector3.forward;
                Pitch=aim.Value.y;
            }

            // A perfect guard that comes down for a punch, a step or a grab needs its rest too.
            internal void LowerGuard()
            {
                if(Guard && Has(Perk.PerfectBlock)) GuardCount=Mathf.RoundToInt(Deck.perfectRest/Step);
                Guard=false;
            }

            internal void UpdateGuard()
            {
                bool up=!Floored && GuardHeld && Dash<=0 && Grip==0 && Swing<=0 && Recover<=0 && Energy>=(Guard?Mathf.Min(Tune.guardKeep,Tune.guardStart):Tune.guardStart);
                if(Has(Perk.PerfectBlock))
                {
                    // Up for a moment, then a rest. The key must be let go before the next one.
                    if(Guard)
                    {
                        if(up && GuardCount<Mathf.RoundToInt(Deck.perfectHold/Step)) GuardCount++;
                        else { up=false; GuardCount=Mathf.RoundToInt(Deck.perfectRest/Step); }
                    }
                    else if(GuardCount>0)
                    {
                        up=false;
                        if(GuardCount>1 || !GuardHeld) GuardCount--;
                    }
                    else if(up) GuardCount=1;
                }
                Guard=up;
            }

            internal void Breathe()
            {
                if(Guard) Energy=Mathf.Max(0,Energy-Tune.guardDrain*Step);
                else if(Sprinting) Energy=Mathf.Max(0,Energy-Tune.sprintDrain*Step);
                else if(RestDelay<=0 && Grip==0 && Charge<=0) Energy=Mathf.Min(MaxStamina,Energy+Tune.recovery*Step);
            }

            internal void CopyMotion(Fighter from)
            {
                Position=from.Position; Velocity=from.Velocity; Facing=from.Facing; Pitch=from.Pitch;
                Tilt=from.Tilt; TiltRate=from.TiltRate; Stride=from.Stride;
                Swing=from.Swing; SwingSpeed=from.SwingSpeed; Kind=from.Kind;
                StrikeDir=from.StrikeDir; StrikePitch=from.StrikePitch;
                AttackId=from.AttackId; ResolvedId=from.ResolvedId;
                Charge=from.Charge; Link=from.Link; Depth=from.Depth; Open=from.Open; Recover=from.Recover; Teeter=from.Teeter;
                Energy=from.Energy; Stun=from.Stun; HP=from.HP; Grip=from.Grip; Guard=from.Guard;
                Cards=from.Cards; Gear=from.Gear; State=from.State; Down=from.Down; DownDuration=from.DownDuration; Need=from.Need; Progress=from.Progress; Buffer=from.Buffer; Buffered=from.Buffered; BufferClick=from.BufferClick; Click=from.Click; RestDelay=from.RestDelay; GuardCount=from.GuardCount; Armed=from.Armed; Spared=from.Spared; Outcome=from.Outcome; Pending=Follow=null; Aim=null; Impact=false;
                Slide=from.Slide; Dash=from.Dash; DashWait=from.DashWait; RamRest=from.RamRest; Sprinting=from.Sprinting;
                Grounded=from.Position.y>=-.001f && from.Position.y<.001f && from.Teeter>=0;
                Body.CopyFooting(from.Body);
            }
        }
    }

    internal sealed partial class RingBody
    {
        internal void CopyFooting(RingBody from)
        {
            Support=from.Support;
            System.Array.Copy(from.Injury,Injury,N);
            System.Array.Copy(from.Point,Point,N);
        }

        // Step rhythm only. The full stance needs the whole body solver.
        internal void AdvanceGait(RingMatch.Fighter p)
        {
            float pace=Flat(p.Velocity).magnitude;
            if(pace<=.43f || !p.Grounded) return;
            p.Stride=Mathf.Repeat(p.Stride+Step/Mathf.Lerp(.265f,Tune.runningStep,Mathf.Clamp01(pace/4)),2);
        }
    }
}
