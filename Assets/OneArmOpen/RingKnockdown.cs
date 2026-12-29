using UnityEngine;

namespace OneArmOpen
{
    internal enum Footing { Standing, Staggered, Downed, Recovering, StandingAgain, Eliminated }
    internal enum Defeat { None, Health, RingOut, Technical }

    internal sealed partial class RingMatch
    {
        const int PressBuffer=3;

        internal sealed partial class Fighter
        {
            internal KnockdownRules Rules=new KnockdownRules();
            internal Footing State;
            internal Defeat Cause;
            internal float Stun, Progress, Sprawl, Hold;
            internal int Need, Knockdowns;
            internal bool RecoverHeld, TimedOut;
            // A throw on its way to the rival in this step.
            internal Vector3 Thrust;
            internal float Effort;
            float wobble, rise, riseLength, stunRest, pressWait, settle, strain;
            int presses;

            // On the floor or still getting up. No attacks, guard or footwork.
            internal bool Floored => State==Footing.Downed || State==Footing.Recovering;
            internal bool Settling => settle>0;
            internal float Stability => Traction*Mathf.Lerp(.7f,1,Body.Support);

            internal void ClearKnockdown()
            {
                State=Footing.Standing;
                Cause=Defeat.None;
                Stun=Progress=Sprawl=Hold=Down=DownDuration=Immune=0;
                wobble=rise=riseLength=stunRest=pressWait=settle=strain=0;
                Need=Knockdowns=presses=0;
                RecoverHeld=TimedOut=false;
            }

            // Host only. A short buffer forgives bunched network messages. It is
            // emptied at a fixed pace, so faster pressing gains nothing.
            internal void PressRecover()
            {
                if(State==Footing.Downed && !RecoverHeld) presses=Mathf.Min(PressBuffer,presses+1);
            }

            internal void AddStun(int part,int damage)
            {
                if(Floored || Immune>0) return;
                float zone=part<=1?Rules.headStun:part<=4?Rules.bodyStun:Rules.limbStun;
                float gain=Mathf.Max(0,damage-Rules.stunFreeDamage)*Rules.stunPerDamage*zone;
                if(gain<=0) return;
                Stun=Mathf.Min(Desperate?99:100,Stun+gain);
                stunRest=Rules.stunDelay;
            }

            internal void Wobble(float seconds)
            {
                if(State!=Footing.Standing && State!=Footing.Staggered) return;
                wobble=Mathf.Max(wobble,seconds);
                State=Footing.Staggered;
            }

            // One place decides between shrugging off a hit, a stagger and a fall.
            internal void Unbalance(Vector3 dir,float force)
            {
                if(HP<=0 || Floored || Immune>0 || Teeter!=0) return;
                float limit=Rules.fallForce+(Has(Perk.Concrete)?Deck.concreteStands:0)-(Has(Perk.Jack)?Deck.jackWeaker:0)-LegLoss*.85f-Loss(Zone.Hips)*.6f
                    -Stun*.01f*Rules.stunWeakness-(State==Footing.Staggered?Rules.staggerWeakness:0);
                float total=force+Tilt.magnitude*3;
                bool severe=total>=Rules.severeForce || Stun>=100;
                // A rail or rope saves you from an ordinary hit, not from a severe one.
                if(Desperate) { if(total>=Rules.staggerForce) Wobble(Rules.staggerTime); }
                else if(severe || total>=limit && Grip!=2)
                    Topple(dir,Stun>=100?1:Mathf.InverseLerp(limit,Rules.severeForce+1,total));
                else if(total>=Rules.staggerForce) Wobble(Rules.staggerTime);
            }

            // A card floors this fighter, whatever the force. Protection and holding on at the edge still count.
            internal bool Knock(Vector3 dir,float severity)
            {
                if(HP<=0 || Floored || Immune>0 || Teeter!=0) return false;
                if(Desperate) { Show(Slot.Heart); return false; }
                Topple(dir,severity);
                return true;
            }

            // After both punches: throws, healing, the fall of a missed hammer blow and a last breath.
            internal void Settle()
            {
                // Limited here and not in Strike, so that two hits in one step end the same for both.
                if(Launched)
                {
                    var flight=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(Velocity,Vector3.up),Tune.mostFlight);
                    Velocity=new Vector3(flight.x,Velocity.y,flight.z);
                    Launched=false;
                }
                if(Slung && !Has(Perk.Concrete) && (Floored || Knock(Velocity,Deck.hammerFall))) Healed-=Deck.openHandSlam;
                if(Snagged && HP>0 && !Floored && Immune<=0)
                {
                    Wobble(Deck.hookStun);
                    Recover=Mathf.Max(Recover,Deck.hookLock);
                }
                Slung=Snagged=false;
                if(Healed!=0 && HP>0) HP=Mathf.Clamp(HP+Healed,1,Mathf.Max(HP,MaxHP));
                Healed=0;
                if(Fumbled && HP>0 && !Floored && Teeter==0)
                {
                    if(Desperate) Show(Slot.Heart);
                    else
                    {
                        Show(Slot.Hand);
                        Topple(StrikeDir,0);
                    }
                }
                Fumbled=false;
                // A fall costs what was stored. Not before both punches have counted.
                if(Floored)
                {
                    Armed=0;
                    if(Has(Perk.Payback)) GuardCount=0;
                }
            }

            internal void Survive()
            {
                if(HP>0 || !LastBreath || Position.y<-.5f) return;
                Spared=true;
                HP=Deck.notDeadBack;
                Topple(-Facing,1);
                Show(Slot.Heart);
            }

            void Topple(Vector3 dir,float severity)
            {
                float count=Rules.fallPresses+severity*Rules.severityPresses+Stun*.01f*Rules.stunPresses
                    +Knockdowns*Rules.repeatPresses;
                Need=Mathf.Clamp(Mathf.RoundToInt(count),Rules.minPresses,Mathf.Max(Rules.minPresses,Rules.maxPresses));
                Knockdowns++;
                State=Footing.Downed;
                Down=DownDuration=Rules.recoverTime;
                FallDir=dir.sqrMagnitude>.001f?Vector3.ProjectOnPlane(dir,Vector3.up).normalized:-Facing;
                Progress=pressWait=wobble=strain=0;
                presses=0;
                Swing=Buffer=Link=Charge=Open=Recover=Slide=Dash=0;
                Sprinting=false;
                Body.Fall(FallDir,2+severity*2.4f);
                Pending=null;
                Guard=false;
                Grip=0;
            }

            internal void AdvanceFooting(Fighter other)
            {
                Immune=Mathf.Max(0,Immune-Step);
                settle=Mathf.Max(0,settle-Step);
                wobble=Mathf.Max(0,wobble-Step);
                stunRest=Mathf.Max(0,stunRest-Step);
                if(stunRest<=0) Stun=Mathf.Max(0,Stun-Rules.stunFade*Step);
                if(other.Grip!=1 && Grip!=1) strain=0;
                switch(State)
                {
                    case Footing.Downed:
                        Sprawl=Mathf.MoveTowards(Sprawl,1,Step/.26f);
                        pressWait=Mathf.Max(0,pressWait-Step);
                        if(RecoverHeld)
                        {
                            presses=0;
                            Progress+=Rules.holdRate*Step;
                        }
                        else if(presses>0 && pressWait<.001f)
                        {
                            presses--;
                            Progress++;
                            pressWait=Rules.pressInterval;
                            Body.Struggle();
                        }
                        if(Progress>=Need-.001f) Rise(other);
                        else
                        {
                            Down=Mathf.Max(0,Down-Step);
                            if(Down<.001f) TimedOut=true;
                        }
                        break;
                    case Footing.Recovering:
                        rise-=Step;
                        Sprawl=Mathf.SmoothStep(0,1,rise/riseLength);
                        if(rise<=.001f)
                        {
                            State=Footing.StandingAgain;
                            Sprawl=0;
                            Immune=RamRest=Rules.protection;
                            settle=Rules.buttonPause;
                            Stun=Mathf.Min(Stun,Rules.stunAfterStanding);
                            if(Has(Perk.Jack)) Burst(other);
                        }
                        break;
                    case Footing.StandingAgain:
                        if(Immune<=0) State=Footing.Standing;
                        break;
                    case Footing.Staggered:
                        if(wobble<=0) State=Footing.Standing;
                        break;
                }
            }

            // Jack-in-the-Box: whoever stands too close when this fighter gets up flies away.
            void Burst(Fighter other)
            {
                Show(Slot.Heart);
                var way=Vector3.ProjectOnPlane(other.Position-Position,Vector3.up);
                if(way.magnitude>Deck.jackReach || Mathf.Abs(other.Position.y-Position.y)>1 || other.HP<=0) return;
                way=way.sqrMagnitude>.001f?way.normalized:Facing;
                other.Velocity+=way*(Deck.jackPush*other.PushTaken)+Vector3.up*Deck.jackLift;
                other.TiltRate+=way*4;
                other.Slide=Mathf.Max(other.Slide,Tune.slideHeavy);
                other.Grounded=false;
                other.Dash=0;
                other.Grip=0;
                if(other.Teeter>0) other.Teeter=-1;
                other.Wobble(Rules.staggerTime);
            }

            void Rise(Fighter other)
            {
                State=Footing.Recovering;
                Progress=Need;
                Down=0;
                rise=riseLength=Rules.riseTime;
                // Getting up always breaks a pin. The holder needs a rest before the next one.
                if(other.Grip==1)
                {
                    other.Grip=0;
                    other.Hold=Rules.maxHold;
                    other.Recover=Mathf.Max(other.Recover,.2f);
                }
            }

            // Being hauled past the edge of your balance for long enough is a fall.
            internal void Trip(Fighter other)
            {
                // Being dragged off or swung around does this. Leaning away by yourself does not.
                var away=Vector3.ProjectOnPlane(other.Position-Position,Vector3.up).normalized;
                var pull=Vector3.Cross(Vector3.up,other.Facing)*other.Input.x+other.Facing*other.Input.y;
                // A holder who only keeps looking at a rival walking round them is not swinging them.
                var side=Vector3.Cross(Vector3.up,-away);
                var walk=Vector3.Cross(Vector3.up,Facing)*Input.x+Facing*Input.y;
                float round=Vector3.Dot(Velocity-other.Velocity,side);
                // Only as much of the turn as their own steps can explain.
                float own=Mathf.Abs(Vector3.Dot(walk,side))*Tune.pace;
                float follow=Vector3.Dot(walk,side)*round>0?Mathf.Clamp(round,-own,own)/Mathf.Max(.5f,Vector3.ProjectOnPlane(other.Position-Position,Vector3.up).magnitude)*Mathf.Rad2Deg:0;
                bool hauled=Mathf.Abs(other.TurnRate-follow)>65 && Mathf.Abs(other.TurnRate)>65 || Vector3.Dot(pull,away)>.35f;
                if(!hauled || Floored || Desperate || Immune>0 || Teeter!=0 || Grip==2 || other.Grip!=1 || Tilt.magnitude<SupportRadius*.93f)
                {
                    strain=Mathf.Max(0,strain-Step);
                    return;
                }
                strain+=Step;
                if(strain>=Rules.tripTime) Topple(Tilt,0);
            }

            // Holding the rival tires the arm. Rest is slower than holding, so letting
            // go for a moment cannot make a hold endless.
            internal void TireHold(Fighter other)
            {
                if(Grip!=1)
                {
                    Hold=Mathf.Max(0,Hold-Step*.8f);
                    return;
                }
                Hold+=Step;
                Energy-=(other.State==Footing.Downed?Rules.dragStamina:Rules.holdStamina)*(Has(Perk.OpenHand)?Deck.openHandHold:1)*Step;
                RestDelay=Mathf.Max(RestDelay,.3f);
                if(Hold<Rules.maxHold && Energy>0) return;
                Energy=Mathf.Max(0,Energy);
                Grip=0;
                Recover=Mathf.Max(Recover,.2f);
            }

            // A hook that lets go needs a moment, or a rival could be caught again and again without ever acting.
            internal void RestHook()
            {
                if(Gear==Kit.Hook) Hold=Mathf.Max(Hold,Rules.regrabHold+Deck.hookTired);
            }
            internal bool CanHoldRival => !Floored && Hold<=Rules.regrabHold && Energy>=Tune.holdMinimum;
        }

        // Turning while holding swings the rival around the holder.
        static Vector3 Leverage(Fighter holder,Fighter rival)
        {
            if(holder.Grip!=1) return Vector3.zero;
            var arm=Vector3.ProjectOnPlane(rival.Position-holder.Position,Vector3.up);
            float length=arm.magnitude;
            if(length<.2f) return Vector3.zero;
            arm/=length;
            var offset=Vector3.ProjectOnPlane(holder.Facing*length-arm*length,arm);
            var slide=Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(rival.Velocity-holder.Velocity,Vector3.up),arm);
            var force=(offset*holder.Rules.leverage-slide*4)*holder.Stability;
            return Vector3.ClampMagnitude(force,holder.Rules.maxLeverage)*Step;
        }

        // Turning speed, forward speed, footing, a healthy hand and stamina all count.
        // Measured here, done in Land once both fighters have acted. So two throws at once favour nobody.
        static void Throw(Fighter p,Fighter other)
        {
            var rules=p.Rules;
            var arm=Vector3.ProjectOnPlane(other.Position-p.Position,Vector3.up).normalized;
            float along=Mathf.Clamp(Vector3.Dot(p.Velocity,arm),0,4);
            if(Mathf.Abs(p.TurnRate)<=65 && along<=1.6f || p.Energy<rules.lightThrowStamina) return;
            float spin=Mathf.Clamp(p.TurnRate*.013f,-5,5);
            float quality=rules.throwPower*p.Stability*(1-p.Loss(Zone.Hand)*.3f)
                *Mathf.Lerp(rules.tiredThrow,1,Mathf.InverseLerp(0,70,p.Energy));
            var push=(Vector3.Cross(Vector3.up,arm)*spin+arm*(1.2f+along*.6f))*quality;
            float effort=Mathf.InverseLerp(1.2f,5.2f,push.magnitude);
            float cost=Mathf.Lerp(rules.lightThrowStamina,rules.heavyThrowStamina,effort);
            if(cost>p.Energy)
            {
                push*=p.Energy/cost;
                cost=p.Energy;
            }
            p.Energy-=cost;
            p.RestDelay=Mathf.Max(p.RestDelay,.5f);
            p.Hold=Mathf.Max(p.Hold,rules.regrabHold+.4f);
            p.Thrust=push;
            p.Effort=effort;
        }

        static void Land(Fighter p,Fighter other,Vector3 push,float effort)
        {
            if(push==Vector3.zero) return;
            var rules=p.Rules;
            bool limp=other.Floored;
            float card=other.PushTaken;
            if(p.Has(Perk.OpenHand)) { card*=CombatRules.Now.cards.openHandThrow; other.Slung=!limp; p.Show(Slot.Hand); }
            if(other.PushTaken!=1) other.Show(Slot.Feet);
            other.Velocity+=push*(limp?.85f:1)/other.Mass*card+Vector3.up*(limp?.4f:.75f+effort*.7f);
            other.Unbalance(push,push.magnitude);
            p.Velocity-=push*.28f;
            // Somebody who is already tipping over the rim goes out when thrown that way.
            if(other.Teeter>0 && other.Grip!=2)
            {
                var at=other.Position;
                var outward=Mathf.Abs(at.x)>Mathf.Abs(at.z)?Vector3.right*Mathf.Sign(at.x):Vector3.forward*Mathf.Sign(at.z);
                if(Vector3.Dot(push,outward)*card/other.Mass>1) other.Teeter=-1;
            }
            // Whoever is thrown on their feet needs a moment to find their balance. Time for one good punch.
            if(limp || other.Floored || other.Immune>0 || other.Has(Perk.Concrete)) return;
            other.Open=Mathf.Max(other.Open,Mathf.Lerp(rules.lightThrowOpen,rules.heavyThrowOpen,effort));
            other.Recover=Mathf.Max(other.Recover,Mathf.Lerp(rules.lightThrowOpen,rules.heavyThrowOpen,effort)*rules.throwDaze);
        }

        // A handle in reach comes first. Otherwise take the nearest point on a rope.
        static bool FindAnchor(Vector3 hand,float reach,out Vector3 anchor)
        {
            anchor=Vector3.zero;
            float best=reach*reach;
            bool found=false;
            foreach(var candidate in Anchors)
            {
                float distance=(candidate-hand).sqrMagnitude;
                if(distance>=best) continue;
                best=distance; anchor=candidate; found=true;
            }
            if(found) return true;
            best*=.56f;
            for(int side=0;side<8;side++)
            {
                float sign=(side&1)==0?-1:1, half=(side&2)==0?-1:1;
                bool alongZ=side<4;
                float t=half*Mathf.Clamp((alongZ?hand.z:hand.x)*half,Gap+.08f,Edge-.27f);
                var point=alongZ?new Vector3(sign*Edge,.91f,t):new Vector3(t,.91f,sign*Edge);
                float distance=(point-hand).sqrMagnitude;
                if(distance>=best) continue;
                best=distance; anchor=point; found=true;
            }
            return found;
        }
    }

    internal sealed partial class RingBody
    {
        // The part that was hit decides how the body goes down.
        internal void Fall(Vector3 dir,float force)
        {
            var side=Vector3.Cross(Vector3.up,dir)*((LastZone&1)==0?1:-1);
            void Fling(Zone zone,Vector3 by) => speed[(int)zone]+=by*force;
            if(LastZone>=(int)Zone.LThigh)
            {
                // Legs swept away: the feet fly up and the body drops flat.
                foreach(var foot in new[]{Zone.LFoot,Zone.RFoot,Zone.LShin,Zone.RShin}) Fling(foot,dir*.9f+Vector3.up*.7f);
                Fling(Zone.Head,-dir*.7f);
                Fling(Zone.Chest,-dir*.5f);
            }
            else if(LastZone>=(int)Zone.Chest && LastZone<=(int)Zone.Hips)
            {
                // Folded in the middle.
                Fling(Zone.Belly,dir*.9f);
                Fling(Zone.Hips,dir*.9f);
                Fling(Zone.Head,-dir*.35f+Vector3.down*.4f);
                Fling(Zone.LFoot,-dir*.3f);
                Fling(Zone.RFoot,-dir*.3f);
            }
            else
            {
                // The head goes first, twisting, and the legs follow over the top.
                Fling(Zone.Head,dir*1.3f+Vector3.up*.35f+side*.5f);
                Fling(Zone.Chest,dir*.9f+Vector3.up*.3f+side*.25f);
                Fling(Zone.LFoot,Vector3.up*.55f-dir*.2f);
                Fling(Zone.RFoot,Vector3.up*.3f+dir*.15f);
            }
        }

        // Each counted press heaves the limp body off the floor.
        internal void Struggle()
        {
            speed[(int)Zone.Chest]+=Vector3.up*.7f;
            speed[(int)Zone.Head]+=Vector3.up*.8f;
            speed[(int)Zone.LShin]+=Vector3.up*1.1f;
        }
    }
}
