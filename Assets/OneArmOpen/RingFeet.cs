using UnityEngine;

namespace OneArmOpen
{
    // Sprint, quick step and shoulder ram. The host decides, the guest's look-ahead runs the same code.
    internal sealed partial class RingMatch
    {
        internal sealed partial class Fighter
        {
            internal bool SprintHeld, Sprinting;
            // Seconds left of: sliding after a hit, a quick step, the pause before the next quick step.
            internal float Slide, Dash, DashWait;
            // Seconds in which nobody can ram this fighter: just rammed, or just back on their feet.
            internal float RamRest;
            // Hit in this step.
            internal bool Launched;

            // Whole steps. A rest too small to matter would last one step longer here than on the guest's screen.
            static float Less(float left) => left<Step*1.5f?0:left-Step;

            internal void UpdateFeet()
            {
                Slide=Less(Slide);
                RamRest=Less(RamRest);
                Armed=Less(Armed);
                DashWait=Less(DashWait);
                bool dashing=Dash>0;
                Dash=Less(Dash);
                // The step ends at a run, not at full speed.
                if(dashing && Dash<=0 && Grounded)
                {
                    var flat=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(Velocity,Vector3.up),Tune.pace);
                    Velocity=new Vector3(flat.x,Velocity.y,flat.z);
                }
                Sprinting=SprintHeld && !Guard && !Floored && Grounded && Grip==0 && Charge<=0 && Swing<=0
                    && Recover<=0 && Slide<=0 && Dash<=0 && Teeter==0 && Input.y>.5f && !Has(Perk.Concrete)
                    && Energy>(Sprinting?0:Tune.sprintStart);
                if(Sprinting) RestDelay=Mathf.Max(RestDelay,.25f);
            }

            // The punch pressed together with the step comes out as soon as the arm is free.
            internal void StepAndPunch()
            {
                QuickStep();
                if(Follow.HasValue && HP>0 && !Floored && Grip==0 && Teeter>=0)
                {
                    Buffered=Follow.Value;
                    Buffer=Tune.clickMemory;
                    BufferClick=FollowClick;
                }
                Follow=null;
            }

            // Out of the way, or into range. Nothing protects you during it: a punch that reaches you still counts.
            internal void QuickStep()
            {
                // Once the glove has landed, its way back can be cut short.
                bool free=Swing<=0 || ResolvedId==AttackId && Outcome!=Result.Miss;
                if(HP<=0 || Floored || !Grounded || Grip!=0 || Teeter<0 || Recover>0 || Dash>0 || DashWait>0 || !free) return;
                bool slip=Has(Perk.SlipStep);
                float cost=slip?Deck.slipCost:Tune.dashCost;
                if(Energy<cost) return;
                var way=Vector3.Cross(Vector3.up,Facing)*Input.x+Facing*Input.y;
                way=way.sqrMagnitude>.04f?way.normalized:-Facing;
                Energy-=cost;
                RestDelay=Mathf.Max(RestDelay,Tune.punchRest);
                Swing=Buffer=0;
                Sprinting=false;
                LowerGuard();
                Dash=slip?Deck.slipTime:Tune.dashTime;
                DashWait=slip?Deck.slipPause:Tune.dashPause;
                Velocity=way*(slip?Deck.slipSpeed:Tune.dashSpeed)+Vector3.up*Velocity.y;
                TiltRate+=way*1.1f;
            }

            // The one who runs into somebody stops too.
            internal void Bounce(bool blocked)
            {
                Sprinting=false;
                bool over=Has(Perk.Bulldozer) && !blocked;
                Energy=Mathf.Max(0,Energy-(over?Deck.dozerCost:Tune.ramCost));
                Recover=Mathf.Max(Recover,blocked?Tune.ramBlocked:Tune.ramRest);
                RestDelay=Mathf.Max(RestDelay,Tune.punchRest);
                var flat=Vector3.ProjectOnPlane(Velocity,Vector3.up)*(blocked?-.3f:over?Deck.dozerKeeps:.35f);
                Velocity=new Vector3(flat.x,Velocity.y,flat.z);
            }
        }

        static float Closing(Fighter p,Fighter other)
        {
            var way=Vector3.ProjectOnPlane(other.Position-p.Position,Vector3.up).normalized;
            return Vector3.Dot(Vector3.ProjectOnPlane(p.Velocity-other.Velocity,Vector3.up),way);
        }

        // Fast enough, and at somebody who stands: this run may go all the way through.
        static bool Charges(Fighter p,Fighter other) => p.Sprinting && !other.Floored && other.RamRest<=0 && !other.Slipping && other.HP>0
            && Vector3.Dot(p.Facing,Vector3.ProjectOnPlane(other.Position-p.Position,Vector3.up).normalized)>.6f
            && Closing(p,other)>CombatRules.Now.ramSpeed;

        // Bulldozer: a floored rival is no obstacle. They stay where they are.
        static bool RollsOver(Fighter p,Fighter rival) => p.Has(Perk.Bulldozer) && !p.Floored && rival.Floored && p.Grip==0 && rival.Grip!=1;

        static bool Rams(Fighter p,Fighter other)
        {
            if(!Charges(p,other)) return false;
            var gap=other.Position-p.Position;
            return Mathf.Abs(gap.y)<.7f && new Vector2(gap.x,gap.z).sqrMagnitude<.95f*.95f;
        }

        static bool Shields(Fighter who,Fighter from) => who.Guard
            && Vector3.Dot(who.Facing,(from.Position-who.Position).normalized)>CombatRules.Now.guardFacing;

        // Both rams are measured before either one changes anything, so running into each other favours nobody.
        void Ram()
        {
            Fighter a=Players[0], b=Players[1];
            bool first=Rams(a,b), second=Rams(b,a);
            if(!first && !second) return;
            var way=Vector3.ProjectOnPlane(b.Position-a.Position,Vector3.up).normalized;
            float speed=Closing(a,b);
            bool stopA=Shields(b,a), stopB=Shields(a,b);
            if(first) a.Bounce(stopA);
            if(second) b.Bounce(stopB);
            if(first) Rammed(b,way,speed,a,stopA);
            if(second) Rammed(a,-way,speed,b,stopB);
        }

        static float RamPush(Fighter p,float speed,Fighter by,bool blocked) => speed*CombatRules.Now.ramPush*(blocked?.35f:1)*by.Mass/p.Mass;

        static void Rammed(Fighter p,Vector3 dir,float speed,Fighter by,bool blocked)
        {
            var tune=CombatRules.Now;
            float push=RamPush(p,speed,by,blocked);
            var knock=dir*push+Vector3.up*(blocked?0:.9f);
            knock=new Vector3(knock.x*p.PushTaken,knock.y,knock.z*p.PushTaken);
            p.Velocity+=knock;
            p.Body.Struck+=knock;
            p.TiltRate+=dir*(push*.9f);
            p.Slide=Mathf.Max(p.Slide,blocked?tune.slideJab:tune.slide);
            p.Sprinting=false;
            p.Dash=0;
            p.RamRest=Mathf.Max(p.RamRest,tune.ramPause);
            int taken=blocked?0:Mathf.Min(tune.ramDamage,p.HP);
            p.HP-=taken;
            p.HitCount=(p.HitCount+1)&255;
            p.HitTotal=(p.HitTotal+taken)&255;
            p.HitDepth=1;
            p.HitKind=PunchKind.Running;
            p.HitResult=blocked?Result.Block:Result.Clean;
            p.HitSpot=-dir*.2f;
            p.Body.LastZone=(int)(blocked?Zone.Hand:Zone.Chest);
            if(blocked) return;
            p.Charge=0;
            p.Recover=Mathf.Max(p.Recover,tune.flinch);
            if(by.Has(Perk.Bulldozer))
            {
                by.Show(Slot.Feet);
                if(p.Has(Perk.Concrete)) p.Wobble(p.Rules.staggerTime); else p.Knock(dir,tune.cards.dozerFall);
            }
            p.Unbalance(dir,speed*tune.ramForce);
            if(p.Teeter>0 && p.Grip!=2) p.Teeter=-1;
        }

        // Rope Rocket: the ropes throw this fighter back in, faster than it came.
        static bool Rocket(ref float position,ref float velocity,float previous,float along)
        {
            if(Mathf.Abs(along)<Gap || Mathf.Abs(along)>Edge+.1f || Mathf.Abs(previous)>Edge || Mathf.Abs(position)<=RopeLine) return false;
            float side=Mathf.Sign(position);
            var deck=CombatRules.Now.cards;
            if(velocity*side<deck.rocketFrom) return false;
            velocity=-side*deck.rocketSpeed;
            position=side*RopeLine;
            return true;
        }
    }
}
