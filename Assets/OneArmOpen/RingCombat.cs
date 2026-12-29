using UnityEngine;

namespace OneArmOpen
{
    internal enum PunchKind { Straight, Jab, Hook, Uppercut, Overhand, Charged, Running }
    internal enum Result { None, Miss, Block, Clean, Counter }

    // Seconds to contact and recovery are in the attacker's neutral tempo.
    // Counter is an outcome determined at impact, never a request from a client.
    internal readonly struct PunchSpec
    {
        internal readonly int Damage, Cost;
        internal readonly float Start, Duration, Range, Push, Lift, Twist, Miss;
        internal readonly string Name;
        PunchSpec(string name,PunchRules r)
        {
            Name=name; Damage=r.damage; Cost=r.cost; Duration=r.duration;
            // The glove must arrive before the punch is over, whatever the sliders say.
            Start=Mathf.Min(r.windup,r.duration*.9f); Range=r.range;
            Push=r.push; Lift=r.lift; Twist=r.twist; Miss=r.miss;
        }
        static readonly string[] Names={"STRAIGHT","JAB","HOOK","UPPERCUT","OVERHAND","CHARGED","RUNNING"};
        internal static PunchSpec For(PunchKind kind) => new(Names[(int)kind],CombatRules.Now.Punch(kind));
        internal float Contact => RingMatch.SwingLength*(1-Start/Duration);
    }

    internal sealed partial class RingMatch
    {
        internal static float LoadThreshold => CombatRules.Now.chargeTime;
        internal static float LinkTime => CombatRules.Now.comboTime;
        internal static bool IsStrike(Move m)=>m==Move.Punch || m==Move.Jab ||
            m==Move.Hook || m==Move.Uppercut || m==Move.PowerUp || m==Move.Auto;

        internal sealed partial class Fighter
        {
            internal PunchKind Kind;
            internal Result Outcome;
            internal int AttackId, ResolvedId, Depth;
            internal float Charge, Link, Open, Recoil, Drive, LastLoad;
            internal Move Buffered;
            // The last hit this fighter took, for the feedback on both screens. Stays until the next one.
            internal int HitCount, HitTotal, HitDepth;
            // Stamina earned by this tick's hit. Paid after both punches have landed, so a trade favours nobody.
            internal float Earned;
            internal PunchKind HitKind;
            internal Result HitResult;
            // From the centre of the struck body part to the point of contact.
            internal Vector3 HitSpot;
            internal float Radius => Reach+(Swing>0 || Impact ? Spec.Range:0);
            internal PunchSpec Spec => PunchSpec.For(Kind);
            internal bool ReadyHand => HP>0 && !Floored && Teeter>=0 && Grip==0 && Recover<=0
                                  && !Guard && !GuardHeld;
            internal void ClearCombat()
            {
                Kind=PunchKind.Straight;
                Outcome=Result.None;
                Charge=Link=Open=Recoil=Drive=LastLoad=0;
                AttackId=ResolvedId=Depth=0;
                Earned=0;
                Buffered=Move.Punch;
                PendingClick=ActingClick=BufferClick=Click=0;
                Follow=null;
                Impact=false;
            }

            // One button for every light punch: the next hit of a combo when there is one, else a running punch
            // or a jab. Chosen at the moment the arm is free, so an early click still becomes the right punch.
            internal Move Choose()
            {
                var next=Kind==PunchKind.Jab?(Input.y>.5f?Move.Punch:Move.Hook):Kind==PunchKind.Uppercut?Move.Jab:Move.Uppercut;
                if(Link>0 && CanLink(Select(next)) && Energy>=Price(Select(next))) return next;
                return Select(Move.Punch)==PunchKind.Running && Energy>=Price(PunchKind.Running)?Move.Punch:Move.Jab;
            }

            internal PunchKind Select(Move command) => command switch
            {
                Move.Auto=>Select(Choose()),
                Move.Jab=>PunchKind.Jab,
                Move.Hook=>PunchKind.Hook,
                Move.Uppercut=>PunchKind.Uppercut,
                Move.PowerUp=>Charge>=LoadThreshold?PunchKind.Charged:PunchKind.Overhand,
                _=>Grounded && (Sprinting || Dash>0) && Vector3.Dot(Velocity,Facing)>CombatRules.Now.runningSpeed ? PunchKind.Running:PunchKind.Straight
            };
            internal float Price(PunchKind kind)=>Desperate?0:PunchSpec.For(kind).Cost+CombatRules.Now.Item(Gear).extraCost;
            internal bool CanLink(PunchKind next)
            {
                if(Link<=0 || Link>LinkTime-.12f || Depth>=ComboLength || Vector3.Dot(Facing,StrikeDir)<.57f)
                    return false;
                return Kind==PunchKind.Jab && (next==PunchKind.Straight || next==PunchKind.Running || next==PunchKind.Hook)
                    || Kind==PunchKind.Hook && next==PunchKind.Uppercut
                    || Kind==PunchKind.Uppercut && next==PunchKind.Jab && Has(Perk.DrumRoll);
            }

            internal void BeginStrike(Move command,Fighter other)
            {
                var next=Select(command);
                float price=Price(next);
                bool linked=CanLink(next);
                float load=Charge;
                Charge=0;
                if(!ReadyHand || Energy<price || Swing>0 && !linked) return;
                Depth=linked?Depth+1:1;
                Kind=next;
                LastLoad=next==PunchKind.Charged?Mathf.InverseLerp(LoadThreshold,FullCharge,load):0;
                AttackId++;
                Click=ActingClick;
                Outcome=Result.None;
                Recoil=Open=Link=Buffer=0;
                Swing=SwingLength;
                SwingSpeed=SwingLength/Spec.Duration*Tempo*(linked?CombatRules.Now.comboSpeed:1);
                StrikeDir=Facing;
                StrikePitch=Pitch;
                Momentum=Vector3.Dot(Velocity,Facing);
                Spin=Mathf.Clamp01(Mathf.Abs(TurnRate)/420);
                float lateral=Mathf.Abs(Vector3.Dot(Velocity,Vector3.Cross(Vector3.up,Facing)));
                Drive=Kind==PunchKind.Hook?Mathf.Clamp01(Spin+lateral*.24f):
                        Kind==PunchKind.Uppercut?Mathf.Clamp01(-Momentum*.27f):Mathf.Clamp01(Momentum*.25f);
                Energy-=price;
                RestDelay=Kind==PunchKind.Jab?CombatRules.Now.jabRest:CombatRules.Now.punchRest;
                // Coil away from the strike, then drive off the stance foot.
                TiltRate-=StrikeDir*(Spec.Twist*.29f);
                // A combo follows the rival it knocks back, just far enough for the next punch to arrive.
                if(linked)
                {
                    float gap=Vector3.Dot(Vector3.ProjectOnPlane(other.Position-Position,Vector3.up),StrikeDir);
                    float away=Vector3.Dot(other.Velocity-Velocity,StrikeDir);
                    Velocity+=StrikeDir*Mathf.Clamp((gap-1.2f)/Spec.Start+Mathf.Max(0,away)*.7f,.68f,CombatRules.Now.comboStep);
                }
            }

            internal void ProgressStrike(ref Move? move)
            {
                Body.Heal();
                Link=Mathf.Max(0,Link-Step);
                Open=Mathf.Max(0,Open-Step);
                Recoil=Mathf.MoveTowards(Recoil,0,Step*5.9f);
                Buffer=Mathf.Max(0,Buffer-Step);
                if(Charge>0)
                {
                    if(!ReadyHand || Charge>CombatRules.Now.chargeLimit)Charge=0;
                    else if(move!=Move.PowerUp)Charge+=Step;
                }
                if(move.HasValue)
                {
                    Buffer=0;
                    if(move!=Move.PowerUp) Charge=0;
                    // A click while the arm is busy, dazed or guarding waits for its turn. The newest one counts.
                    if(IsStrike(move.Value) && move!=Move.PowerUp && HP>0 && !Floored && Grip==0 && Teeter>=0 &&
                       (Swing>0 || Recover>0 || Guard))
                    {
                        Buffered=move.Value;
                        Buffer=CombatRules.Now.clickMemory;
                        BufferClick=ActingClick;
                    }
                }
                else if(Buffer>0)
                {
                    move=Buffered;
                    ActingClick=BufferClick;
                }

                float before=Swing;
                Swing=Mathf.Max(0,Swing-Step*SwingSpeed);
                Impact=false;
                if(before<=0 || ResolvedId==AttackId)return;
                if(Swing<=Spec.Contact)
                {
                    ResolvedId=AttackId;
                    Impact=true;
                }
                else if(Grounded && Kind!=PunchKind.Straight)
                {
                    float phase=(SwingLength-Swing)/(SwingLength-Spec.Contact);
                    float impulse=Kind==PunchKind.Jab?.19f:Kind==PunchKind.Running?.85f:.52f;
                    Velocity+=StrikeDir*(Mathf.Sin(Mathf.PI*phase)*impulse*Step*SwingSpeed/Spec.Start);
                }
            }

            internal void Missed()
            {
                Outcome=Result.Miss;
                float amount=Spec.Miss;
                bool heavy=amount>CombatRules.Now.heavyMiss;
                Open=Kind==PunchKind.Jab?CombatRules.Now.openAfterJab:heavy?CombatRules.Now.openAfterHeavy:CombatRules.Now.openAfterPunch;
                Link=0;
                Velocity+=StrikeDir*amount;
                TiltRate+=StrikeDir*(amount*.59f);
                if(Kind==PunchKind.Hook) TiltRate-=Vector3.Cross(Vector3.up,StrikeDir)*1.65f;
                // The feet are free again well before the opening closes.
                Recover=Mathf.Max(Recover,Kind==PunchKind.Jab?CombatRules.Now.lockAfterJab:heavy?CombatRules.Now.lockAfterHeavy:CombatRules.Now.lockAfterPunch);
                if(heavy) Wobble(Rules.staggerTime);
                if(Has(Perk.DrumRoll))
                {
                    Energy=Mathf.Max(0,Energy-Deck.drumMiss);
                    Open=Mathf.Max(Open,CombatRules.Now.openAfterHeavy);
                }
                RestDelay=Open+CombatRules.Now.missRest;
            }

            internal bool Continues => Kind==PunchKind.Jab || Kind==PunchKind.Hook || Kind==PunchKind.Uppercut && Has(Perk.DrumRoll);

            // Spring Glove throws the puncher back as well.
            internal void Kickback(bool blocked)
            {
                Velocity-=StrikeDir*(Deck.springRecoil*(blocked?.5f:1)*PushTaken);
                Slide=Mathf.Max(Slide,Tune.slideJab);
            }

            internal void Confirm(bool blocked,bool counter)
            {
                Outcome=blocked?Result.Block:counter?Result.Counter:Result.Clean;
                Link=!blocked && Depth<ComboLength && Continues?LinkTime:0;
                Recoil=blocked?1:Kind==PunchKind.Jab?.46f:.79f;
                TiltRate-=StrikeDir*(Recoil*.64f);
                Body.KickHand(StrikeDir,Recoil);
                if(!blocked) SwingSpeed*=CombatRules.Now.landedSpeed;
            }
        }

        static void Strike(Fighter p,Fighter other,Vector3 relative,Vector3 going,float power,int part)
        {
            if (part<0)
            {
                p.Missed();
                if(other.Has(Perk.Showboat)) { p.Open*=CombatRules.Now.cards.showboatOpen; other.Show(Slot.Guard); }
                if(p.Gear==Kit.Hammer && p.Kind is (PunchKind.Overhand or PunchKind.Charged)) p.Fumbled=true;
                if(p.Has(Perk.Vampire))
                    p.Healed-=p.Kind==PunchKind.Jab?CombatRules.Now.cards.vampireMissJab:CombatRules.Now.cards.vampireMiss;
                return;
            }
            var tune=CombatRules.Now;
            var deck=tune.cards;
            bool blocked=other.Guard && Vector3.Dot(other.Facing,(p.Position-other.Position).normalized)>tune.guardFacing;
            bool counter=!blocked && other.Open>0 && !other.Impact;
            var spec=p.Spec;
            if(blocked && other.Perfect) { Parried(p,other); return; }
            bool punish=counter && p.Has(Perk.Showboat);
            int damage=blocked ? tune.blockDamage : spec.Damage+(counter && !punish?tune.counterDamage:0);
            float shove=blocked ? tune.blockPush : (tune.push+(other.MaxHP-other.HP)*tune.pushPerDamage+(counter?tune.counterPush:0))*spec.Push;
            float closing=Vector3.Dot(relative,p.StrikeDir);
            float square=Vector3.Dot(p.StrikeDir,(other.Position-p.Position).normalized);
            float transfer=Mathf.Clamp(1+closing*.065f-(1-square)*.85f,.65f,1.3f);
            float gear=tune.Item(p.Gear).power;
            float chain=p.Depth>1?tune.comboPower+tune.comboStepPower*p.Drive:0;
            float weight=1+chain+p.Drive*tune.stepPower+p.LastLoad*(p.Has(Perk.Haymaker)?deck.haymakerPower:tune.fullChargePower);
            transfer=Mathf.Clamp(transfer+p.Drive*.14f+p.Spin*.12f,.65f,1.45f);
            if(blocked)
            {
                part=(int)Zone.Hand;
                if(other.Has(Perk.Payback)) damage=Mathf.RoundToInt(damage*deck.paybackBlock);
            }
            else
            {
                float glancing=Mathf.Lerp(tune.grazing,1,Mathf.InverseLerp(.73f,.94f,square));
                float strength=power*gear*glancing*weight*p.CardPower*(punish?deck.showboatPower:1);
                damage=Mathf.RoundToInt(damage*Mathf.Clamp(strength,tune.weakestHit,tune.strongestHit));
                if(p.Has(Perk.Payback) && p.GuardCount>0)
                {
                    damage+=p.GuardCount;
                    p.GuardCount=0;
                    p.Show(Slot.Guard);
                }
                damage=Mathf.Min(damage,tune.mostDamage);
            }
            // The spring glove takes damage away, not push.
            shove*=Mathf.Clamp(transfer*power*(p.Gear==Kit.Spring?1:gear)
                    *(blocked?1:weight)/other.Mass,tune.leastPush,tune.mostPush);
            var dir=p.StrikeDir;
            if(!blocked && p.Kind==PunchKind.Hook)
                dir=(dir-Vector3.Cross(Vector3.up,dir)*(.53f+.42f*p.Drive)).normalized;
            float lift=blocked?.14f:spec.Lift;
            // Punching a fighter on the floor hurts less and never extends the count.
            if(other.Floored)
            {
                damage=Mathf.Max(1,Mathf.RoundToInt(damage*other.Rules.floorDamage));
                shove*=.5f;
                lift*=.35f;
            }
            if(counter) other.Open=0;
            p.Confirm(blocked,counter);
            // Fighting pays: part of the effort comes back, but not for hitting someone on the floor. The extra
            // stamina a heavy item costs stays spent.
            if(!blocked && !other.Floored) p.Earned=spec.Cost*tune.landedReturn;
            // What cards add to a push only moves the rival. Falls are decided by the punch itself.
            float fly=shove*other.PushTaken;
            if(other.PushTaken!=1) other.Show(Slot.Feet);
            if(p.Gear==Kit.Spring)
            {
                fly*=deck.springPush;
                if(!blocked) lift+=deck.springLift;
                p.Kickback(blocked);
                p.Show(Slot.Hand);
            }
            other.Body.Hit(other,part,dir,damage,shove);
            other.TiltRate+=dir*(shove*(p.Kind==PunchKind.Uppercut && !blocked?1.5f:1.1f));
            p.Velocity+=p.StrikeDir*(blocked?-.24f:.56f*spec.Push);
            // A last hit takes no more than the health that is left.
            int taken=Mathf.Min(damage,other.HP);
            other.HP-=taken;
            other.HitCount=(other.HitCount+1)&255;
            other.HitTotal=(other.HitTotal+taken)&255;
            other.HitDepth=p.Depth;
            other.HitKind=p.Kind;
            other.HitResult=p.Outcome;
            other.HitSpot=other.Body.Spot(p,other,part);
            // Walking into a punch stops you first, so every hit moves the one it lands on.
            if(!blocked) other.Velocity+=dir*(Mathf.Max(0,-Vector3.Dot(going,dir))*tune.stopping);
            var knock=dir*fly+Vector3.up*lift;
            other.Velocity+=knock;
            other.Launched=true;
            other.Body.Struck+=knock;
            other.Slide=Mathf.Max(other.Slide,blocked || p.Kind==PunchKind.Jab?tune.slideJab:p.Kind is PunchKind.Overhand or PunchKind.Charged?tune.slideHeavy:tune.slide);
            other.Dash=0;
            other.Sprinting=false;
            other.Grounded=false;
            if(blocked)
            {
                other.Energy=Mathf.Max(0,other.Energy-tune.blockCost*(other.Has(Perk.Bouncy)?deck.bouncyCost:1));
                if(other.Has(Perk.Bouncy))
                {
                    p.Velocity-=dir*(tune.push*spec.Push*deck.bouncyPush*p.PushTaken);
                    p.TiltRate-=dir*(tune.push*spec.Push);
                    p.Slide=Mathf.Max(p.Slide,tune.slide);
                    other.Show(Slot.Guard);
                }
                if(other.Has(Perk.Payback))
                {
                    other.GuardCount=Mathf.Min(deck.paybackMost,other.GuardCount+Mathf.RoundToInt(spec.Damage*p.CardPower));
                    other.Show(Slot.Guard);
                }
                other.RestDelay=tune.blockRest;
                if(other.Energy<tune.guardKeep) { other.Recover=tune.guardBreak; other.Guard=false; }
            }
            else
            {
                other.Charge=0;
                other.Link=0;
                // Recovery expires before the earliest combo branch. Hits cannot
                // continually extend knockdown immunity or freeze movement.
                other.Recover=Mathf.Max(other.Recover,p.Kind==PunchKind.Jab?tune.flinchJab:tune.flinch);
                other.AddStun(part,damage);
                bool standing=!other.Floored;
                bool heavy=p.Kind is PunchKind.Overhand or PunchKind.Charged;
                if(p.Gear==Kit.Hammer && heavy && other.Knock(dir,deck.hammerFall)) p.Show(Slot.Hand);
                if(p.Has(Perk.Haymaker) && p.Kind==PunchKind.Charged && p.LastLoad>=deck.haymakerFloors && other.Knock(dir,1)) p.Show(Slot.Hand);
                if(p.Armed>0)
                {
                    p.Armed=0;
                    p.Show(Slot.Feet);
                    other.Knock(dir,deck.hammerFall);
                }
                other.Unbalance(dir,shove);
                if(punish) p.Show(Slot.Guard);
                if(p.Has(Perk.DrumRoll) && p.Depth>tune.comboLength) p.Show(Slot.Hand);
                if(p.Has(Perk.Vampire) && standing)
                {
                    p.Healed+=Mathf.Max(1,Mathf.RoundToInt(taken*deck.vampireHeal));
                    p.Show(Slot.Heart);
                }
                if(other.HP==0 && !other.LastBreath) other.Velocity+=dir*2.8f+Vector3.up*2.4f;
                if(other.Teeter>0 && other.Grip!=2) other.Teeter=-1;
            }
        }

        // A guard raised at the last moment: nothing gets through, and the attacker reels.
        static void Parried(Fighter p,Fighter other)
        {
            var deck=CombatRules.Now.cards;
            p.Confirm(true,false);
            p.Wobble(deck.perfectStagger);
            p.Open=Mathf.Max(p.Open,deck.perfectOpen);
            p.Recover=Mathf.Max(p.Recover,deck.perfectLock);
            p.TiltRate-=p.StrikeDir*2.4f;
            p.Velocity-=p.StrikeDir*1.2f;
            other.HitCount=(other.HitCount+1)&255;
            other.HitDepth=1;
            other.HitKind=p.Kind;
            other.HitResult=Result.Block;
            other.Body.LastZone=(int)Zone.Hand;
            other.HitSpot=other.Body.Spot(p,other,(int)Zone.Hand);
            other.Show(Slot.Guard);
        }
    }
}
