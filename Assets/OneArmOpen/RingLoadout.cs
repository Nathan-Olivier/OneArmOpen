using UnityEngine;

namespace OneArmOpen
{
    internal enum Arena { Ring, Ice, Gym, Roof }
    // What the hand holds. The three items come with their HAND card.
    internal enum Kit { Glove, Hammer, Hook, Spring }
    // Four places for a card. A new card replaces the one in its place.
    internal enum Slot { Hand, Feet, Guard, Heart }
    // The order travels over the network. Up to 31 cards fit.
    internal enum Perk
    {
        Hammer, Spring, Hook, OpenHand, Haymaker, DrumRoll,
        SlipStep, Bulldozer, RopeRocket, Concrete, Feather,
        PerfectBlock, Bouncy, Showboat, Payback,
        Glass, NotDead, Cornered, Jack, Vampire
    }

    // Every card gives something big and takes something away. What a card does stands beside the rule it changes:
    // search for Perk.<name>. Its numbers are CardRules in the Impact asset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class Loadout
    {
        internal const int Count=20, Slots=4;
        internal static readonly string[] Arenas = { "The Ring", "Ice Rink", "Trap Gym", "Rooftop" };
        internal static readonly string[] Equipment = { "Glove", "Sledgehammer", "Fishing hook", "Spring glove" };
        internal static readonly string[] SlotNames = { "HAND", "FEET", "GUARD", "HEART" };

        internal readonly struct Card
        {
            internal readonly string Name, Gain, Price;
            internal readonly Slot Slot;
            // Rare means strange, not stronger.
            internal readonly bool Rare;
            // Cards that help this one, and cards of a rival that this one answers.
            internal readonly int Fits, Answers;
            internal Card(Slot slot,bool rare,string name,string gain,string price,int fits,int answers)
            { Slot=slot; Rare=rare; Name=name; Gain=gain; Price=price; Fits=fits; Answers=answers; }
        }

        static int Set(params Perk[] cards) { int all=0; foreach(var c in cards) all|=1<<(int)c; return all; }

        internal static readonly Card[] Cards = {
            new(Slot.Hand,false,"Sledgehammer","Heavy punches always floor your rival.","Miss one and you fall over. No grabbing.",
                Set(Perk.Jack,Perk.RopeRocket,Perk.Showboat),Set(Perk.Payback)),
            new(Slot.Hand,false,"Spring Glove","Long reach, and every punch launches your rival.","Half damage, and you fly back too.",
                Set(Perk.Concrete,Perk.Bouncy,Perk.RopeRocket),Set(Perk.Feather,Perk.Cornered,Perk.Jack)),
            new(Slot.Hand,false,"Fishing Hook","Grab from far away and stun your rival.","A missed grab leaves you open. Weaker punches.",
                Set(Perk.Bulldozer,Perk.Payback,Perk.Concrete),Set(Perk.Feather,Perk.SlipStep,Perk.PerfectBlock,Perk.Bouncy,Perk.NotDead,Perk.Spring)),
            new(Slot.Hand,false,"Open Hand","Throws slam your rival down. Holding costs half.","Your punches do {0}% less damage.",
                Set(Perk.Bulldozer,Perk.Jack,Perk.Payback),Set(Perk.PerfectBlock,Perk.Bouncy,Perk.Showboat,Perk.Payback,Perk.NotDead,Perk.Cornered)),
            new(Slot.Hand,true,"Haymaker","Keep charging for up to {0} damage.","All quick punches do half damage.",
                Set(Perk.SlipStep,Perk.PerfectBlock,Perk.Glass,Perk.Concrete),Set(Perk.Concrete,Perk.Bouncy,Perk.Cornered)),
            new(Slot.Hand,true,"Drum Roll","Combos never stop: after the uppercut, jab again.","Every miss burns {0} stamina.",
                Set(Perk.Vampire,Perk.Feather,Perk.Payback),Set(Perk.Haymaker,Perk.Showboat,Perk.Glass,Perk.PerfectBlock)),

            new(Slot.Feet,true,"Slip Step","Quick steps go right through punches.","Only {0} stamina instead of {1}.",
                Set(Perk.Showboat,Perk.Haymaker,Perk.Glass),Set(Perk.Hammer,Perk.Haymaker,Perk.Bulldozer,Perk.Vampire)),
            new(Slot.Feet,false,"Bulldozer","Sprint into your rival to floor them.","You can barely brake.",
                Set(Perk.OpenHand,Perk.Hook,Perk.NotDead),Set(Perk.Payback,Perk.Haymaker)),
            new(Slot.Feet,true,"Rope Rocket","Ropes fire you out, and your next punch floors.","You walk {0}% slower.",
                Set(Perk.Hammer,Perk.Glass,Perk.Haymaker,Perk.Spring),Set(Perk.DrumRoll,Perk.Showboat)),
            new(Slot.Feet,false,"Concrete Shoes","Punches, throws and pulls barely move you.","Slow walk, and no sprint.",
                Set(Perk.Spring,Perk.Bouncy,Perk.Haymaker),Set(Perk.Spring,Perk.OpenHand,Perk.Bulldozer,Perk.RopeRocket,Perk.Hook,Perk.Jack)),
            new(Slot.Feet,false,"Featherweight","You run {0}% faster.","Every hit sends you flying.",
                Set(Perk.Showboat,Perk.DrumRoll,Perk.Vampire),Set(Perk.Hammer,Perk.Haymaker,Perk.Concrete,Perk.Hook)),

            new(Slot.Guard,true,"Perfect Block","Guard at the last moment to stun the attacker.","Your guard drops by itself after {0} s.",
                Set(Perk.Haymaker,Perk.Hammer,Perk.Concrete),Set(Perk.Hammer,Perk.RopeRocket,Perk.DrumRoll,Perk.Vampire)),
            new(Slot.Guard,false,"Bouncy Guard","Blocking throws the attacker back.","Each block costs double stamina.",
                Set(Perk.Concrete,Perk.Spring,Perk.Vampire),Set(Perk.DrumRoll,Perk.RopeRocket,Perk.Vampire,Perk.Glass)),
            new(Slot.Guard,false,"Showboat","Punish a miss for double damage.","You can never guard.",
                Set(Perk.SlipStep,Perk.Feather,Perk.Glass,Perk.Hammer),Set(Perk.Hammer,Perk.Hook,Perk.Haymaker)),
            new(Slot.Guard,true,"Payback","Punches you block power up your next hit.","Blocks let triple damage through.",
                Set(Perk.DrumRoll,Perk.OpenHand,Perk.NotDead),Set(Perk.DrumRoll,Perk.Glass)),

            new(Slot.Heart,false,"Glass Cannon","All punches do {0}% more damage.","Only {1} health instead of {2}.",
                Set(Perk.SlipStep,Perk.Showboat,Perk.Haymaker,Perk.RopeRocket),Set(Perk.Concrete,Perk.OpenHand)),
            new(Slot.Heart,true,"Not Dead Yet","Your first knockout is only a knockdown.","Only {0} health instead of {1}.",
                Set(Perk.Payback,Perk.Hammer,Perk.Bulldozer),Set(Perk.Glass,Perk.Haymaker)),
            new(Slot.Heart,true,"Cornered","Below {0} health, punches are free and you cannot fall.","{1} less stamina. No guard below {0} health.",
                Set(Perk.Concrete,Perk.DrumRoll,Perk.Haymaker),Set(Perk.Hammer,Perk.Bulldozer,Perk.Glass)),
            new(Slot.Heart,false,"Jack-in-the-Box","Getting up blasts your rival away.","You fall more easily.",
                Set(Perk.Hammer,Perk.OpenHand,Perk.Concrete),Set(Perk.OpenHand,Perk.Bulldozer,Perk.Hammer)),
            new(Slot.Heart,true,"Vampire","Clean hits heal you.","Every miss costs health.",
                Set(Perk.DrumRoll,Perk.Feather,Perk.Bouncy),Set(Perk.NotDead,Perk.Cornered))
        };

        // The numbers on a card come from the same settings as the rules.
        internal static (string gain,string price) Describe(int card)
        {
            var now=CombatRules.Now;
            var c=now.cards;
            static int Percent(float share) => Mathf.RoundToInt(share*100);
            string Put(string text,params object[] with) => string.Format(System.Globalization.CultureInfo.InvariantCulture,text,with);
            string gain=Cards[card].Gain, price=Cards[card].Price;
            return (Perk)card switch
            {
                Perk.OpenHand=>(gain,Put(price,Percent(1-c.openHandDamage))),
                Perk.Haymaker=>(Put(gain,Mathf.RoundToInt(now.charged.damage*(1+c.haymakerPower))),price),
                Perk.DrumRoll=>(gain,Put(price,c.drumMiss)),
                Perk.SlipStep=>(gain,Put(price,now.stamina-c.slipLess,now.stamina)),
                Perk.RopeRocket=>(gain,Put(price,Percent(1-c.rocketPace))),
                Perk.Feather=>(Put(gain,Percent(c.featherPace-1)),price),
                Perk.PerfectBlock=>(gain,Put(price,c.perfectHold.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture))),
                Perk.Glass=>(Put(gain,Percent(c.glassPower-1)),Put(price,Percent(c.glassPower-1),c.glassHealth,now.health)),
                Perk.NotDead=>(gain,Put(price,c.notDeadHealth,now.health)),
                Perk.Cornered=>(Put(gain,c.corneredHealth),Put(price,c.corneredHealth,c.corneredLess)),
                _=>(gain,price)
            };
        }

        internal static bool Has(int cards,int card) => (cards & 1<<card)!=0;
        internal static int Mask(Slot slot)
        {
            int all=0;
            for(int i=0;i<Count;i++) if(Cards[i].Slot==slot) all|=1<<i;
            return all;
        }
        // The card in a slot, or -1.
        internal static int InSlot(int cards,Slot slot)
        {
            for(int i=0;i<Count;i++) if(Cards[i].Slot==slot && Has(cards,i)) return i;
            return -1;
        }
        // Another card of the player that works well with this one, or -1. It must stay when this one comes.
        internal static int Partner(int card,int cards)
        {
            for(int i=0;i<Count;i++)
                if(Has(cards,i) && Cards[i].Slot!=Cards[card].Slot && (Has(Cards[card].Fits,i) || Has(Cards[i].Fits,card))) return i;
            return -1;
        }
        // A card of the rival that this one works well against, or -1.
        internal static int Target(int card,int rival)
        {
            for(int i=0;i<Count;i++) if(Has(rival,i) && Has(Cards[card].Answers,i)) return i;
            return -1;
        }
        // Both take the guard away, so the second price would be free.
        internal static bool Banned(int card,int cards)
            => card==(int)Perk.Showboat && Has(cards,(int)Perk.Cornered) || card==(int)Perk.Cornered && Has(cards,(int)Perk.Showboat);
    }

    internal sealed partial class RingMatch
    {
        internal Arena Map;
        internal bool DraftEnabled;
        internal float Clock;
        internal int Seed;
        int scouted;
        // Choice of a player during a draft: 0 to 2 is a card.
        internal const int Choosing=-1, Kept=3, Watching=4;

        internal static readonly Vector3[] Pads = {
            new(-3.3f,0,-2.7f), new(-3.3f,0,2.7f), new(3.3f,0,-2.7f), new(3.3f,0,2.7f)
        };
        internal static float PadTime(float time,int pad) => Mathf.Repeat(time+pad*1.15f,4.6f);
        internal static bool OverVoid(Arena map,Vector3 p) =>
            map==Arena.Roof && Mathf.Abs(p.x)<.89f && Mathf.Abs(p.z)>1.45f && Mathf.Abs(p.z+4.65f)>.56f;

        internal sealed partial class Fighter
        {
            internal int Cards, Choice = Choosing;
            internal Kit Gear;
            internal readonly int[] Offers = new int[3];
            // Steps the guard has been up, or must rest, with Perfect Block. Stored damage with Payback.
            internal int GuardCount;
            // Seconds left in which the next punch floors, after Rope Rocket.
            internal float Armed;
            // Not Dead Yet has been used this round.
            internal bool Spared;
            // How often the card in each slot did something, two bits for each. For the icons on both screens.
            internal int Worked;
            // Health won or lost to Vampire, and a fall after a missed hammer blow. Paid after both punches, so a trade favours nobody.
            internal int Healed;
            internal bool Fumbled;
            // Thrown by an Open Hand, or caught by a Fishing Hook, in this tick.
            internal bool Slung, Snagged;

            static CardRules Deck => CombatRules.Now.cards;
            internal bool Has(Perk perk) => (Cards & (1 << (int)perk)) != 0;
            internal void Show(Slot slot)
            {
                int at=(int)slot*2;
                Worked=Worked&~(3<<at)|((Worked>>at)+1&3)<<at;
            }
            internal Kit CardItem => Has(Perk.Hammer)?Kit.Hammer:Has(Perk.Hook)?Kit.Hook:Has(Perk.Spring)?Kit.Spring:Kit.Glove;
            internal void ResetCards()
            {
                Gear=CardItem;
                GuardCount=Healed=0;
                Armed=0;
                Spared=Fumbled=Slung=Snagged=false;
            }

            internal int MaxHP => Has(Perk.Glass)?Deck.glassHealth:Has(Perk.NotDead)?Deck.notDeadHealth:Health;
            internal float MaxStamina => MaxEnergy-(Has(Perk.SlipStep)?Deck.slipLess:0)-(Has(Perk.Cornered)?Deck.corneredLess:0);
            internal bool Desperate => Has(Perk.Cornered) && HP>0 && HP<Deck.corneredHealth;
            internal bool CanGuard => !Has(Perk.Showboat) && !Desperate;
            internal bool Slipping => Has(Perk.SlipStep) && Dash>Deck.slipTime-Deck.slipSafe+Step*.5f;
            internal bool Perfect => Has(Perk.PerfectBlock) && Guard && GuardCount<=Mathf.RoundToInt(Deck.perfectWindow/Step);
            internal bool LastBreath => Has(Perk.NotDead) && !Spared;
            // How far pushes carry this fighter.
            internal float PushTaken => Has(Perk.Concrete)?Deck.concretePush:Has(Perk.Feather)?Deck.featherPush:1;
            internal float PaceShare => Has(Perk.Concrete)?Deck.concretePace:Has(Perk.Feather)?Deck.featherPace:Has(Perk.RopeRocket)?Deck.rocketPace:1;
            internal float FullCharge => Mathf.Min(Has(Perk.Haymaker)?Deck.haymakerCharge:Tune.fullCharge,Tune.chargeLimit);
            internal int ComboLength => Has(Perk.DrumRoll)?Deck.drumLength:Tune.comboLength;
            // Share of the normal damage of this punch.
            internal float CardPower
            {
                get
                {
                    float power=Has(Perk.Glass)?Deck.glassPower:1;
                    if(Has(Perk.OpenHand)) power*=Deck.openHandDamage;
                    if(Has(Perk.Haymaker) && Kind!=PunchKind.Charged && Kind!=PunchKind.Overhand) power*=Deck.haymakerQuick;
                    if(Has(Perk.DrumRoll) && Depth>Tune.comboLength) power*=Deck.drumLater;
                    if(Armed>0) power*=Deck.rocketPower;
                    return power;
                }
            }

            internal bool FreeGrab => Gear!=Kit.Hammer;
            static CombatRules Tune => CombatRules.Now;
            internal float Reach => Tune.Item(Gear).reach;
            internal float Power => Mathf.Clamp(1-ArmLoss*Tune.armPower,Tune.leastPower,Tune.mostPower);
            internal float Tempo => Mathf.Clamp(1-ArmLoss*Tune.armSpeed-Tune.Item(Gear).slower,Tune.leastSpeed,Tune.mostSpeed);
            internal float Mass => Mathf.Clamp(1+Tune.Item(Gear).weight-Loss(Zone.Chest)*Tune.chestWeight,Tune.leastWeight,Tune.mostWeight);

            internal void Pick(int slot)
            {
                if(Choice!=Choosing || slot<0 || slot>2) return;
                Choice=slot;
            }
            // Cards change hands only when both have chosen, so nobody can wait and look.
            internal void TakeChoice()
            {
                if(Choice<0 || Choice>2) return;
                int id=Offers[Choice];
                Cards=Cards & ~Loadout.Mask(Loadout.Cards[id].Slot) | 1<<id;
            }
            internal void Keep() { if(Choice==Choosing) Choice=Kept; }
            // Nobody chose in time: fill an empty place, else leave everything as it is.
            internal void PickForMe()
            {
                for(int i=0;i<3 && Choice==Choosing;i++)
                    if(Loadout.InSlot(Cards,Loadout.Cards[Offers[i]].Slot)<0) Pick(i);
                Keep();
            }
        }

        // The loser of a round chooses. The winner joins after the first round and every few rounds after that.
        void Offer()
        {
            Phase=Stage.Draft;
            Timer=CombatRules.Now.chooseUpgrade;
            scouted++;
            var random=new System.Random(Seed+scouted*673);
            int every=Mathf.Max(1,CombatRules.Now.winnerPicksEvery);
            for(int i=0;i<2;i++)
            {
                var p=Players[i];
                p.Choice=i!=Winner || (scouted-1)%every==0 ? Choosing : Watching;
                if(p.Choice==Choosing) Deal(p,Players[1-i],Score[1-i]-Score[i]>=CombatRules.Now.cards.rareWhenBehind,random);
            }
        }

        // Three cards for three different places: one by chance, one that fits what you have, one against your rival.
        void Deal(Fighter p,Fighter rival,bool behind,System.Random random)
        {
            int taken=0;
            bool empty=false;
            for(int s=0;s<Loadout.Slots;s++) empty|=Loadout.InSlot(p.Cards,(Slot)s)<0;
            int Draw(System.Func<int,bool> wish)
            {
                int total=0, chosen=-1;
                for(int id=0;id<Loadout.Count;id++)
                {
                    var card=Loadout.Cards[id];
                    if((taken & 1<<(int)card.Slot)!=0 || Loadout.Has(p.Cards,id) || Loadout.Banned(id,p.Cards)
                        || card.Rare && scouted==1 || !wish(id)) continue;
                    int weight=card.Rare?1:3;
                    total+=weight;
                    // Each candidate replaces the last one with its own share of the chance.
                    if(random.Next(total)<weight) chosen=id;
                }
                if(chosen>=0) taken|=1<<(int)Loadout.Cards[chosen].Slot;
                return chosen;
            }
            int Any() => Draw(_=>true);
            int first=-1;
            if(behind) first=Draw(id=>Loadout.Cards[id].Rare);
            if(first<0 && empty) first=Draw(id=>Loadout.InSlot(p.Cards,Loadout.Cards[id].Slot)<0);
            if(first<0) first=Any();
            int second=Draw(id=>Loadout.Partner(id,p.Cards)>=0);
            if(second<0) second=Any();
            int third=Draw(id=>Loadout.Target(id,rival.Cards)>=0);
            if(third<0) third=Any();
            p.Offers[0]=first; p.Offers[1]=second; p.Offers[2]=third;
        }

        void DraftTick()
        {
            Timer-=Step;
            bool done=true;
            foreach(var p in Players)
            {
                if(Timer<=0) p.PickForMe();
                done&=p.Choice!=Choosing;
            }
            if(!done) return;
            // Everybody sees what was taken before the next round.
            if(!settled)
            {
                settled=true;
                Timer=CombatRules.Now.cards.showChoice;
                foreach(var p in Players) p.TakeChoice();
            }
            if(Timer<=0) { settled=false; NextRound(); }
        }
        bool settled;

        void Environment(Fighter p)
        {
            if(Map!=Arena.Gym || !p.Grounded || p.Teeter!=0) return;
            for(int i=0;i<Pads.Length;i++)
            {
                Vector3 offset=p.Position-Pads[i];
                if(PadTime(Clock,i)<.23f && offset.sqrMagnitude<.94f)
                {
                    p.Velocity+=Vector3.up*3.7f+(offset.sqrMagnitude>.01f?offset.normalized:-Pads[i].normalized)*4;
                    p.TiltRate+=p.Velocity*.45f;
                    p.TiltRate.y=0;
                    p.Grounded=false;
                }
            }
        }
    }
}
