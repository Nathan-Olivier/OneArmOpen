using UnityEngine;

namespace OneArmOpen
{
    internal sealed partial class RingMatch
    {
        internal const float Edge = 6.6f;
        internal const float Gap = 1.25f;
        internal const int Wins = 9;
        internal static int Health => CombatRules.Now.health;
        internal static float MaxEnergy => CombatRules.Now.stamina;
        internal const float Step = .02f;
        // Swings count down from here whatever their duration. A scale, not a balance value.
        internal const float SwingLength = .78f;
        internal const float EdgeGrace = .88f;
        internal const float RopeLine = Edge - .24f;
        const float RopeSpring = 410f, RopeDamping = 5f;
        const float SupportRadius = .25f;
        internal const float Fall = -2.3f;

        internal enum Stage { Waiting, Ready, Fighting, RoundOver, MatchOver, Draft }
        internal enum Move { Punch = 1, Grip, Release, Rematch, First, Second, Third, Jab, Hook, Uppercut, PowerDown, PowerUp, Cancel, Recover, Auto, Dash, Keep }

        internal sealed partial class Fighter
        {
            internal Vector3 Position, Velocity, Facing, Anchor;
            internal Vector2 Input;
            internal float Swing, Stride, Pitch, Energy, Recover, Teeter;
            internal Vector3 StrikeDir;
            // Horizontal torso displacement from the supporting feet, in metres.
            internal Vector3 Tilt, TiltRate;
            internal float Traction => (1f - .4f * Mathf.Clamp01(Tilt.magnitude / SupportRadius))
                * (State==Footing.Staggered ? .82f : 1);
            internal bool GuardHeld, Guard, Impact;
            internal float RestDelay;
            internal int HP, Grip;
            internal bool Grounded;
            internal Move? Pending;
            // Where the player looked when the queued action was made. Null for the host itself.
            internal Vector2? Aim;
            // Number of the guest's click behind the queued move, the move being carried out,
            // the one waiting in Buffer and the swing now running. The guest's screen uses it
            // to show every swing exactly once. Zero for the host and in practice.
            internal int PendingClick, ActingClick, BufferClick, Click;
            // The punch that was pressed together with a quick step.
            internal Move? Follow;
            internal int FollowClick;

            // Turns a button into the next move. The guest's look-ahead uses it too.
            internal void Order(Move move,Vector2? aim,int click)
            {
                if(move==Move.Cancel)
                {
                    Charge=Buffer=0;
                    Pending=Follow=null;
                    Aim=null;
                    return;
                }
                if(move==Move.PowerDown)
                {
                    if(ReadyHand && !Settling && Charge<=0 && Swing<=0 && !Pending.HasValue &&
                       Energy>=Price(PunchKind.Overhand))Charge=.001f;
                    return;
                }
                if(move==Move.PowerUp && Charge<=0)return;
                if(move==Move.Grip || move==Move.Release || move==Move.Dash)Charge=0;
                // A quick step and a punch in the same step: first the step, then the punch, whichever key came first.
                if(IsStrike(move) && move!=Move.PowerUp && Pending==Move.Dash)
                {
                    Follow=move;
                    FollowClick=click;
                    return;
                }
                if(move==Move.Dash && Pending.HasValue && IsStrike(Pending.Value) && Pending!=Move.PowerUp)
                {
                    Follow=Pending;
                    FollowClick=PendingClick;
                }
                else if(move==Move.Dash ? Pending!=Move.Dash : !IsStrike(move)) Follow=null;
                if(IsStrike(move) && (Pending.HasValue || move!=Move.PowerUp && Charge>0))return;
                Pending=move;
                Aim=aim;
                PendingClick=click;
            }
        }

        internal readonly Fighter[] Players = { new Fighter(), new Fighter() };
        internal readonly int[] Score = new int[2];
        internal readonly bool[] Rematch = new bool[2];
        internal Stage Phase { get; private set; }
        internal int Round { get; private set; }
        internal int Winner { get; private set; } = -1;
        internal float Timer { get; private set; }
        // Seconds before the first round of a match, for the way in. 0 starts it like any other round.
        internal float Opening { get; set; }
        // The clock of a round that has not begun stands still while this is set.
        internal bool Hold { get; set; }

        internal int TargetWins { get; set; } = Wins;

        internal RingMatch() => Wait();

        internal void Wait()
        {
            Score[0] = Score[1] = 0;
            Rematch[0] = Rematch[1] = false;
            Winner = -1;
            Round=scouted=0;
            settled=false;
            Clock=0;
            foreach(var p in Players) { p.Cards=0; p.Choice=Choosing; p.HitCount=p.HitTotal=p.Worked=0; }
            ResetFighters();
            Phase = Stage.Waiting;
            Timer = 0;
        }

        internal void Begin()
        {
            Wait();
            Seed=System.Guid.NewGuid().GetHashCode();
            NextRound();
        }

        void ResetFighters()
        {
            for (int i = 0; i < Players.Length; i++)
            {
                var p = Players[i];
                p.Position = new Vector3(i == 0 ? -1.65f : 1.65f, 0, 0);
                p.Facing = i == 0 ? Vector3.right : Vector3.left;
                p.Velocity = p.Tilt = p.TiltRate = Vector3.zero;
                p.Input = Vector2.zero;
                p.HP = p.MaxHP;
                p.Grip = 0;
                p.Anchor = Vector3.zero;
                p.Grounded = true;
                p.Swing = p.Stride = p.Pitch = 0;
                p.Pending = null;
                p.Aim = null;
                p.StrikeDir = p.Facing;
                p.GuardHeld = p.Guard = p.Impact = false;
                p.Recover = p.Teeter = p.RestDelay = 0;
                p.Energy = p.MaxStamina;
                p.ResetBody();
            }
        }

        void NextRound()
        {
            ResetFighters();
            Round++;
            Winner = -1;
            Phase = Stage.Ready;
            Timer = Round==1 && Opening>0 ? Opening : CombatRules.Now.getReady;
        }

        internal void Queue(int player, Move move) => QueueAimed(player,move,null,0);

        internal void QueueAimed(int player, Move move, Vector2? aim, int click)
        {
            if(Phase==Stage.Draft)
            {
                if(move==Move.Keep) Players[player].Keep();
                else if(move>=Move.First && move<=Move.Third) Players[player].Pick((int)move-(int)Move.First);
                return;
            }
            if(move>=Move.First && move<=Move.Third || move==Move.Keep) return;
            if (Phase == Stage.MatchOver && move == Move.Rematch)
            {
                Rematch[player] = true;
                if (Rematch[0] && Rematch[1])
                    Begin();
            }
            else if (Phase == Stage.Fighting && move != Move.Rematch)
            {
                if(move==Move.Recover) Players[player].PressRecover();
                else Players[player].Order(move,aim,click);
            }
        }

        internal void Tick()
        {
            if (Phase==Stage.Draft) { DraftTick(); return; }
            if (Phase==Stage.Ready && Hold) return;
            if (Phase == Stage.Ready || Phase == Stage.RoundOver)
            {
                Timer -= Step;
                if (Timer > 0)
                    return;
                if (Phase == Stage.RoundOver)
                {
                    if(DraftEnabled && Winner>=0 && scouted<CombatRules.Now.upgradesPerMatch) Offer();
                    else NextRound();
                }
                else
                    Phase = Stage.Fighting;
                return;
            }

            if (Phase != Stage.Fighting)
                return;

            Clock+=Step;
            // Both gloves commit before either punch is resolved. Simultaneous
            // hits can knock out both players without favoring the host.
            for(int i=0;i<2;i++) Players[i].Thrust=Vector3.zero;
            for(int i=0;i<2;i++) Prepare(Players[i],Players[1-i]);
            // Both throws were measured above. Neither one may change the other.
            Vector3 thrustA=Players[0].Thrust, thrustB=Players[1].Thrust;
            Land(Players[0],Players[1],thrustA,Players[0].Effort);
            Land(Players[1],Players[0],thrustB,Players[1].Effort);
            foreach(var p in Players) Environment(p);
            // Who runs into whom is settled before either one steers.
            bool ramA=Charges(Players[0],Players[1]), ramB=Charges(Players[1],Players[0]);
            Vector3 paceA=Players[0].Velocity, paceB=Players[1].Velocity;
            Drive(Players[0],Players[1],ramA,paceB);
            Drive(Players[1],Players[0],ramB,paceA);
            // Sample closing speed before either impact changes the other swing.
            Vector3 relative = Players[0].Velocity - Players[1].Velocity;
            // Capture both powers before either fighter takes an injury.
            float powerA=Players[0].Power, powerB=Players[1].Power;
            // Sample both contacts before recoil, knockdown or death can change eligibility.
            var a=Players[0];var b=Players[1];
            int partA=a.Impact && InReach(a,b)?b.Body.Contact(a,b):-1;
            int partB=b.Impact && InReach(b,a)?a.Body.Contact(b,a):-1;
            // Slip Step: the punch goes right through.
            if(partA>=0 && b.Slipping) { partA=-1; b.Show(Slot.Feet); }
            if(partB>=0 && a.Slipping) { partB=-1; a.Show(Slot.Feet); }
            Vector3 goingA=a.Velocity, goingB=b.Velocity;
            if(a.Impact) Strike(a,b,relative,goingB,powerA,partA);
            if(b.Impact) Strike(b,a,-relative,goingA,powerB,partB);
            if(a.Impact && b.Impact)a.Link=b.Link=0;
            foreach(var p in Players)
            {
                p.Energy=Mathf.Min(p.MaxStamina,p.Energy+p.Earned);
                p.Earned=0;
                p.Settle();
            }

            // Resolve both pulls from the same snapshot, including mutual holds.
            Vector3 pullA = GripImpulse(Players[0], Players[1]);
            Vector3 pullB = GripImpulse(Players[1], Players[0]);
            Pull(Players[0], Players[1], pullA);
            Pull(Players[1], Players[0], pullB);
            for(int i=0;i<2;i++) Players[i].Trip(Players[1-i]);
            Ram();
            Separate();
            for(int i=0;i<2;i++)
            {
                var p=Players[i];
                Integrate(p);
            }
            // Both grab targets use post-integration positions.
            for(int i=0;i<2;i++)
            {
                var p=Players[i];
                p.GrabPoint=p.Grip==1?Players[1-i].HoldPoint:p.Anchor;
                p.Body.Solve(p);
            }

            foreach (var p in Players) p.Survive();
            foreach (var p in Players)
                p.Cause = p.Position.y < Fall ? Defeat.RingOut : p.HP <= 0 ? Defeat.Health
                    : p.TimedOut ? Defeat.Technical : Defeat.None;
            bool firstDead = Players[0].Cause != Defeat.None;
            bool secondDead = Players[1].Cause != Defeat.None;
            if (!firstDead && !secondDead)
                return;
            if (firstDead)
                Players[0].HP = 0;
            if (secondDead)
                Players[1].HP = 0;
            foreach (var player in Players)
            {
                player.Grip = 0;
                if (player.Cause != Defeat.None) player.State = Footing.Eliminated;
            }

            Winner = firstDead == secondDead ? -1 : firstDead ? 1 : 0;
            if (Winner >= 0 && ++Score[Winner] >= TargetWins)
            {
                Phase = Stage.MatchOver;
                Timer = 0;
                return;
            }
            Phase = Stage.RoundOver;
            Timer = CombatRules.Now.roundOver;
        }

        void Drive(Fighter p, Fighter rival, bool ram, Vector3 leaving)
        {
            Vector3 right = Vector3.Cross(Vector3.up,p.Facing);
            var direction = right*(p.Input.x*(p.Sprinting?CombatRules.Now.sprintSide:1))+p.Facing*p.Input.y;
            var v = Vector3.ProjectOnPlane(p.Velocity,Vector3.up);
            // Nobody shoves a rival along by walking, sprinting or stepping into them. Only a real ram gets through.
            var gap=Vector3.ProjectOnPlane(rival.Position-p.Position,Vector3.up);
            var towards=gap.normalized;
            bool blocked=!ram && !RollsOver(p,rival) && gap.sqrMagnitude<1.13f*1.13f && Mathf.Abs(p.Position.y-rival.Position.y)<.7f;
            if(blocked && p.Grounded && (p.Dash>0 || rival.Floored || p.Sprinting && rival.RamRest>0))
            {
                float into=Vector3.Dot(v,towards);
                // A sprinter may keep up with a rival who walks away.
                if(p.Dash<=0 && !rival.Floored) into-=Mathf.Max(0,Vector3.Dot(leaving,towards));
                if(into>1) p.Velocity-=towards*(into-1);
                v=Vector3.ProjectOnPlane(p.Velocity,Vector3.up);
            }
            // A quick step keeps its speed. Steering starts again after it.
            // So does the step that follows a rival through a combo, until the glove arrives.
            if(p.Grounded && (p.Dash>0 || p.Depth>1 && p.Recover<=0 && p.Swing>p.Spec.Contact)) { p.SurfaceGrip=1; return; }
            // Let the stance give way a little, but simply pressing forward
            // cannot bulldoze a stationary player out of the arena.
            if(blocked) direction -= towards*Mathf.Max(0,Vector3.Dot(direction,towards));
            float effort=direction.magnitude;
            float friction=(Map==Arena.Ice?.26f:1)
                *(1-CombatRules.Now.footGrip*Mathf.Max(p.Loss(Zone.LFoot),p.Loss(Zone.RFoot)));
            p.SurfaceGrip=friction;
            var tune=p.Body.Tune;
            if(p.Floored) effort=0;
            if(p.Grounded && effort>.05f && p.Recover<=0)
            {
                // Burst of traction on planting a boot, then coast and roll
                // sideways as the opposite knee rises.
                float foot=p.Stride%1;
                float plant=.5f+.5f*Mathf.Cos(foot*2*Mathf.PI);
                var rules=CombatRules.Now;
                float pace=(p.Sprinting ? rules.sprintPace : p.Guard ? rules.guardPace : p.Grip!=0 ? rules.holdPace : rules.pace);
                if(p.Grip==1 && rival.State==Footing.Downed) pace*=p.Has(Perk.OpenHand)?rules.cards.openHandDrag:p.Rules.dragPace;
                pace*=1-p.LegLoss*rules.legPace;
                pace*=p.PaceShare;
                // Steer throughout an attack, with reduced stride while committed.
                if(p.Charge>0)pace*=rules.chargePace;
                if(p.Swing>SwingLength*.58f)pace*=rules.Punch(p.Kind).pace;
                var want=direction*(pace*(.965f+plant*.075f))
                    +right*Mathf.Sin(p.Stride*Mathf.PI)*effort*.19f;
                float drive=friction*p.Traction*(1-.2f*p.Loss(Zone.Belly));
                float steering=Vector3.Dot(v,want)<0 ? 1.22f:1;
                float push=tune.acceleration*(.91f+plant*.22f)*steering*Mathf.Lerp(.79f,1,p.Body.Support)
                    *(p.Slide>0?rules.slideSteering:1);
                // A bulldozer slows down and turns round badly, but speeds up like anybody else.
                if(p.Has(Perk.Bulldozer) && (Vector3.Dot(v,want)<0 || v.sqrMagnitude>want.sqrMagnitude+.2f)) push*=rules.cards.dozerBrakes;
                v=Vector3.MoveTowards(v,want,push*Step*drive);
            }
            else
            {
                float drag=!p.Grounded?.9f:p.State==Footing.Downed?6.2f:p.Slide>0?CombatRules.Now.slideDrag:p.Recover>0?9:p.Swing>SwingLength*.58f?16:rival.Grip==1?Mathf.Min(12,tune.braking):tune.braking;
                if(p.Has(Perk.Bulldozer) && p.Grounded && p.State!=Footing.Downed) drag*=CombatRules.Now.cards.dozerBrakes;
                v=Vector3.MoveTowards(v,Vector3.zero,drag*Step*(p.Grounded?friction:1));
            }
            // Feet plant first. The upper body lags a sharp change of direction.
            p.TiltRate += (Vector3.ProjectOnPlane(p.Velocity,Vector3.up)-v)*.17f;
            p.Velocity=new Vector3(v.x,p.Velocity.y,v.z);
        }

        internal static bool InReach(Fighter p,Fighter other) => InRadius(p,other,p.Radius);
        internal static bool InRadius(Fighter p,Fighter other,float radius)
            => InRadius(p.Position,other.Position,p.Swing>0 ? p.StrikeDir : p.Facing,radius);
        internal static bool InRadius(Vector3 from,Vector3 to,Vector3 facing,float radius)
        {
            var delta=to-from;
            var flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            return Mathf.Abs(delta.y)<.9f && flat.sqrMagnitude<radius*radius
                && Vector3.Dot(facing,flat.normalized)>.73f;
        }

        static void Prepare(Fighter p,Fighter other)
        {
            var move=p.Pending;
            p.Pending=null;
            var aim=p.Aim;
            p.Aim=null;
            p.ActingClick=p.PendingClick;
            p.TurnRate=Mathf.Lerp(p.TurnRate,Mathf.Clamp(Vector3.SignedAngle(p.LastFacing,p.Facing,Vector3.up)/Step,-420,420),.31f);
            p.LastFacing=p.Facing;
            p.AdvanceFooting(other);
            p.TireHold(other);
            if(!p.CanGuard) p.GuardHeld=false;
            p.ProgressStrike(ref move);
            p.RestDelay=Mathf.Max(0,p.RestDelay-Step);
            p.Recover=Mathf.Max(0,p.Recover-Step);
            var facing=p.Facing;
            float pitch=p.Pitch;
            p.TakeAim(aim);
            Commit(p,other,move);
            p.Facing=facing;
            p.Pitch=pitch;
        }

        static void Commit(Fighter p,Fighter other,Move? move)
        {
            // The one-button punch throws a held rival. It never grabs, so a second click cannot take hold again.
            if(move==Move.Release || move==Move.Grip && p.Grip!=0 || move==Move.Auto && p.Grip==1)
            {
                if(p.Grip==1)
                {
                    Throw(p,other);
                    p.RestHook();
                }
                else if(p.Grip==0 && move==Move.Release && p.Swing<=0) p.Gear=Kit.Glove;
                p.Grip=0;
                move=null;
            }
            if(p.GuardHeld)p.Charge=p.Buffer=p.Link=0;
            p.UpdateGuard();
            p.UpdateFeet();
            p.Breathe();
            if(move==Move.Dash) { p.StepAndPunch(); return; }
            if(p.State==Footing.Recovering || p.Floored && move!=Move.Grip || p.Grip!=0 ||
                (p.Recover>0 && !(p.Teeter>0 && move==Move.Grip)) || p.Teeter<0)return;
            if(move.HasValue && IsStrike(move.Value))
            {
                if(move==Move.PowerUp && p.Charge<=0)return;
                p.BeginStrike(move.Value,other);
            }
            else if(move==Move.Grip && p.FreeGrab && p.Swing<=0)
            {
                p.LowerGuard();
                // A downed fighter can still catch a rail or rope, but not the rival.
                var hand=p.Position+Vector3.up*(p.Floored?.42f:.93f);
                if(FindAnchor(hand,p.Gear==Kit.Hook?CombatRules.Now.hookRailReach:CombatRules.Now.railReach,out var anchor))
                {
                    p.Grip=2; p.Anchor=anchor;
                }
                // When stumbling, give the nearest safety handle priority.
                var delta=other.Position-p.Position;
                if(p.CanHoldRival && delta.sqrMagnitude<GrabReach(p)*GrabReach(p) && (p.Grip==0 || p.Teeter==0)
                    && Vector3.Dot(p.Facing,delta.normalized)>.32f)
                {
                    p.Grip=1;
                    if(p.Gear==Kit.Hook) other.Snagged=true;
                }
                // Throwing the hook at nothing leaves you standing there.
                if(p.Gear==Kit.Hook)
                {
                    p.Show(Slot.Hand);
                    if(p.Grip==0 && !p.Floored)
                    {
                        p.Recover=Mathf.Max(p.Recover,CombatRules.Now.cards.hookMiss);
                        p.Open=Mathf.Max(p.Open,CombatRules.Now.cards.hookMiss);
                    }
                }
            }
        }

        static float GrabReach(Fighter p) => p.Gear==Kit.Hook?CombatRules.Now.hookGrabReach:CombatRules.Now.grabReach;

        static Vector3 GripImpulse(Fighter holder, Fighter rival)
        {
            if (holder.Grip == 0) return Vector3.zero;
            bool opponent = holder.Grip == 1;
            Vector3 hand = holder.Position + Vector3.up*.88f;
            Vector3 delta = opponent ? rival.Position - holder.Position : holder.Anchor - hand;
            float length = delta.magnitude;
            Vector3 swing = -Leverage(holder, rival);
            if (length <= 1.05f) return swing;
            Vector3 axis = delta / length;
            Vector3 separating = (opponent ? rival.Velocity : Vector3.zero) - holder.Velocity;
            float load = (length - 1.05f)*43f + Vector3.Dot(separating, axis)*5f;
            float strength=1-.28f*holder.Loss(Zone.Hand);
            if (holder.Gear==Kit.Hook) { strength*=CombatRules.Now.hookStrength; load=Mathf.Min(load,110); }
            if (length > (holder.Gear==Kit.Hook?CombatRules.Now.hookHoldLength:CombatRules.Now.holdLength) || load > CombatRules.Now.holdStrength*strength)
            {
                holder.Grip = 0;
                holder.RestHook();
                holder.Recover = Mathf.Max(holder.Recover, .16f);
                return Vector3.zero;
            }
            return axis * (Mathf.Max(0, load)*Step) + swing;
        }

        static void Pull(Fighter holder, Fighter rival, Vector3 impulse)
        {
            holder.Velocity += impulse;
            Vector3 lean = Vector3.ProjectOnPlane(impulse, Vector3.up)*.42f;
            holder.TiltRate += lean;
            if (holder.Grip != 1) return;
            rival.Velocity -= impulse*Mathf.Min(1,rival.PushTaken);
            rival.TiltRate -= lean;
        }

        static void Balance(Fighter p)
        {
            float support = p.Grip == 2 ? 1.4f : p.Grounded ? 1f : .42f;
            support*=(1-.28f*p.Loss(Zone.Head));
            support*=1-.26f*p.Loss(Zone.Chest)-.18f*p.Loss(Zone.Belly)-.16f*p.Loss(Zone.Hips);
            support*=1-.25f*p.Stun*.01f;
            if(p.State==Footing.Staggered)support*=.78f;
            var tune=p.Body.Tune;
            if(p.Grounded)support*=Mathf.Lerp(.87f,1,p.Body.Support);
            p.TiltRate -= (p.Tilt * (tune.recovery*support) + p.TiltRate * tune.recoveryDamping)*Step;
            p.TiltRate = Vector3.ClampMagnitude(p.TiltRate, 5f);
            p.Tilt = Vector3.ClampMagnitude(p.Tilt + p.TiltRate*Step, SupportRadius);
        }

        void Separate()
        {
            var a = Players[0];
            var b = Players[1];
            var delta = b.Position - a.Position;
            float height = Mathf.Abs(delta.y);
            delta.y = 0;
            float length = delta.magnitude;
            if (height > .85f || length >= .82f)
                return;
            var normal = length > .001f ? delta / length : Vector3.right;
            // Rolling over somebody moves only the one who rolls. Whoever stops on top climbs off sideways.
            bool overB=RollsOver(a,b), overA=RollsOver(b,a);
            if(overA || overB)
            {
                var off=normal*Mathf.Min(.82f-length,.05f);
                var top=overB?a:b;
                if(Vector3.ProjectOnPlane(top.Velocity,Vector3.up).sqrMagnitude<4) top.Position+=overB?-off:off;
                return;
            }
            var correction = normal * ((.82f - length) * .5f);
            a.Position = Inside(a.Position,a.Position-correction);
            b.Position = Inside(b.Position,b.Position+correction);
            float impulse = Mathf.Max(0, Vector3.Dot(a.Velocity - b.Velocity, normal)) * .52f;
            a.Velocity -= normal * impulse;
            b.Velocity += normal * impulse;
            // Feet are checked by the collision. The upper mass carries on.
            a.TiltRate+=normal*(impulse*.48f);
            b.TiltRate-=normal*(impulse*.48f);
        }

        // Making room never puts anybody over the edge. Only a push, a punch or their own feet can.
        Vector3 Inside(Vector3 from,Vector3 to)
        {
            for(int axis=0;axis<3;axis+=2)
            {
                float limit=Mathf.Max(Edge-.03f,Mathf.Abs(from[axis]));
                to[axis]=Mathf.Clamp(to[axis],-limit,limit);
            }
            // The holes of the Rooftop count as an edge too.
            return OverVoid(Map,to) && !OverVoid(Map,from)?from:to;
        }

        internal static readonly Vector3[] Anchors = MakeAnchors();

        static Vector3[] MakeAnchors()
        {
            var anchors = new Vector3[16];
            float[] spans = { -Edge+.27f, -Gap-.08f, Gap+.08f, Edge-.27f };
            for (int i = 0; i < spans.Length; i++)
            {
                anchors[i * 4] = new Vector3(-Edge, .91f, spans[i]);
                anchors[i * 4 + 1] = new Vector3(Edge, .91f, spans[i]);
                anchors[i * 4 + 2] = new Vector3(spans[i], .91f, -Edge);
                anchors[i * 4 + 3] = new Vector3(spans[i], .91f, Edge);
            }
            return anchors;
        }

        void Integrate(Fighter player)
        {
            Balance(player);
            var previous = player.Position;
            player.Velocity.y -= 17.5f * Step;
            var next = previous + player.Velocity * Step;
            if (previous.y >= -.01f && previous.y < 1.18f)
            {
                if(player.Has(Perk.RopeRocket) && !player.Floored && player.Grip==0 &&
                    (Rocket(ref next.x,ref player.Velocity.x,previous.x,next.z) || Rocket(ref next.z,ref player.Velocity.z,previous.z,next.x)))
                {
                    player.Armed=CombatRules.Now.cards.rocketTime;
                    player.Slide=Mathf.Max(player.Slide,CombatRules.Now.slide);
                    player.Dash=0;
                    player.Show(Slot.Feet);
                }
                Bounce(ref next.x, ref player.Velocity.x, previous.x, next.z);
                Bounce(ref next.z, ref player.Velocity.z, previous.z, next.x);
            }

            // A heel catches on the rim once. Step toward centre or grab the
            // handle before the timer expires. An exposed second hit tips you out.
            if(OverVoid(Map,next)) player.Teeter=-1;
            bool over=Mathf.Max(Mathf.Abs(next.x),Mathf.Abs(next.z))>Edge;
            // A limp body cannot step back in, so a slow slide stops at the rim.
            // Only a real shove, pull or throw carries it out.
            if(over && player.State==Footing.Downed && previous.y>=-.01f && next.y<=0 && player.Teeter==0
                && Mathf.Max(Mathf.Abs(previous.x),Mathf.Abs(previous.z))<=Edge)
            {
                bool sideways=Mathf.Abs(next.x)>Edge;
                float outward=sideways?player.Velocity.x*Mathf.Sign(next.x):player.Velocity.z*Mathf.Sign(next.z);
                if(outward<player.Rules.rimCatchSpeed)
                {
                    if(sideways){next.x=Mathf.Sign(next.x)*(Edge-.01f);player.Velocity.x=0;}
                    else {next.z=Mathf.Sign(next.z)*(Edge-.01f);player.Velocity.z=0;}
                    over=Mathf.Max(Mathf.Abs(next.x),Mathf.Abs(next.z))>Edge;
                }
            }
            // The rim only catches somebody who is at the rim. Whoever comes down further out is gone.
            if(over && previous.y>=-.01f && next.y<=0 && Mathf.Max(Mathf.Abs(next.x),Mathf.Abs(next.z))>Edge+RimReach) player.Teeter=-1;
            if(over && previous.y>=-.01f && next.y<=0 && player.Teeter>=0)
            {
                if(player.Teeter==0) player.Teeter=EdgeGrace;
                player.Teeter-=Step;
                if(player.Teeter>0)
                {
                    bool side=Mathf.Abs(next.x)>Edge;
                    var outward=side?Vector3.right*Mathf.Sign(next.x):Vector3.forward*Mathf.Sign(next.z);
                    float push=Vector3.Dot(outward,player.Velocity);
                    player.Velocity-=outward*Mathf.Max(0,push);
                    next-=outward*(Vector3.Dot(next,outward)-Edge-.03f);
                    next.y=0; player.Velocity.y=0;
                    if(player.Grip==2) player.Velocity-=outward*1.8f;
                }
                else player.Teeter=-1;
            }
            if(!over && player.Teeter>0) player.Teeter=0;
            // Nobody hangs under the ring on a rail.
            if(player.Teeter<0 && player.Grip==2) player.Grip=0;
            player.Grounded=previous.y>=-.01f && next.y<=0 && (!over || player.Teeter>0) && player.Teeter>=0;
            if (player.Grounded)
            {
                next.y = 0;
                player.Velocity.y = 0;
            }
            player.Position = next;
        }

        // Further than anybody runs or steps in one tick.
        const float RimReach=.35f;
        static void Bounce(ref float position, ref float velocity, float previous, float along)
        {
            if (Mathf.Abs(along) < Gap || Mathf.Abs(along) > Edge + .1f
                || Mathf.Abs(previous) > Edge || Mathf.Abs(position) <= RopeLine)
                return;

            // Finite travel keeps a high-speed collision on the safe side of the rim.
            float side = Mathf.Sign(position);
            float compression = Mathf.Min(Mathf.Abs(position)-RopeLine, Edge-.025f-RopeLine);
            float outward = velocity*side;
            if (Mathf.Abs(position) >= Edge-.025f)
                outward = Mathf.Min(outward, 0f);
            float tension = Mathf.Max(0f, compression*RopeSpring + outward*RopeDamping);
            velocity = side*(outward - tension*Step);
            position = side*(RopeLine + compression);
        }
    }
}
