using UnityEngine;

namespace OneArmOpen
{
    // The fight numbers: Resources/Impact.asset. Knockdowns, recovery, holds and throws are in DownButNotOut.asset,
    // footwork and balance in RubberBones.asset. Move a slider while playing to feel
    // the change at once. The host's values decide the match, so both players need the same build.
    [CreateAssetMenu(menuName="One Arm Open/Combat settings")]
    public sealed class CombatSettings : ScriptableObject
    {
        public CombatRules rules = new CombatRules();
        public FeedbackRules feedback = new FeedbackRules();
    }

    [System.Serializable]
    public sealed class PunchRules
    {
        [Range(0,80)] public int damage = 15;
        [Tooltip("Stamina spent when the punch starts, hit or miss.")]
        [Range(0,100)] public int cost = 22;
        [Tooltip("Seconds until the glove lands.")]
        [Range(.04f,1)] public float windup = .21f;
        [Tooltip("Seconds for the whole punch.")]
        [Range(.2f,2)] public float duration = .78f;
        [Tooltip("Metres added to the reach of the arm.")]
        [Range(-1,1)] public float range;
        [Range(0,3)] public float push = 1;
        [Range(0,5)] public float lift = .95f;
        [Tooltip("How far the body coils away before the punch.")]
        [Range(0,3)] public float twist = 1;
        [Tooltip("Metres per second the puncher stumbles forward after hitting thin air.")]
        [Range(0,10)] public float miss = 4.6f;
        [Tooltip("Share of the walking pace left while throwing it.")]
        [Range(0,1)] public float pace = .62f;

        public PunchRules() { }
        internal PunchRules(int damage,int cost,float windup,float duration,float range,float push,float lift,float twist,float miss,float pace)
        {
            this.damage=damage; this.cost=cost; this.windup=windup; this.duration=duration; this.range=range;
            this.push=push; this.lift=lift; this.twist=twist; this.miss=miss; this.pace=pace;
        }
    }

    [System.Serializable]
    public sealed class ItemRules
    {
        [Tooltip("Metres from the fighter.")]
        [Range(.5f,4)] public float reach = 1.92f;
        [Tooltip("Stamina added to every punch.")]
        [Range(0,40)] public int extraCost;
        [Tooltip("Times normal damage and push.")]
        [Range(.2f,3)] public float power = 1;
        [Tooltip("Slows every punch down.")]
        [Range(0,.6f)] public float slower;
        [Tooltip("Makes the fighter harder to push.")]
        [Range(0,1)] public float weight;

        public ItemRules() { }
        internal ItemRules(float reach,int extraCost,float power,float slower,float weight)
        {
            this.reach=reach; this.extraCost=extraCost; this.power=power; this.slower=slower; this.weight=weight;
        }
    }

    // What each card gives and takes. RingLoadout.cs has the cards themselves.
    [System.Serializable]
    public sealed class CardRules
    {
        [Header("Hand")]
        [Tooltip("How bad the fall is after a heavy blow of the sledgehammer.")]
        [Range(0,1)] public float hammerFall = .5f;
        [Tooltip("Times normal push. Comes on top of the limits.")]
        [Range(1,4)] public float springPush = 2;
        [Range(0,5)] public float springLift = 1;
        [Tooltip("Metres per second the puncher flies back.")]
        [Range(0,8)] public float springRecoil = 2.5f;
        [Tooltip("Seconds open after grabbing at nothing with the hook.")]
        [Range(0,2)] public float hookMiss = .44f;
        [Tooltip("Seconds a rival staggers after being caught by the hook.")]
        [Range(0,2)] public float hookStun = .9f;
        [Tooltip("Seconds a rival caught by the hook cannot act.")]
        [Range(0,1)] public float hookLock = .5f;
        [Tooltip("How tired the arm is after letting go of a hooked rival. .8 is a second without grabbing.")]
        [Range(0,3)] public float hookTired = .8f;
        [Range(1,3)] public float openHandThrow = 1.6f;
        [Tooltip("Damage of a throw. It never knocks out by itself.")]
        [Range(0,60)] public int openHandSlam = 20;
        [Range(.1f,1)] public float openHandHold = .5f;
        [Range(.2f,1)] public float openHandDrag = .9f;
        [Range(.2f,1)] public float openHandDamage = .8f;
        [Tooltip("Seconds for the biggest charge.")]
        [Range(.5f,3)] public float haymakerCharge = 1.4f;
        [Tooltip("Extra power of the biggest charge.")]
        [Range(0,3)] public float haymakerPower = 1.5f;
        [Tooltip("Share of the charge from which it always floors.")]
        [Range(0,1)] public float haymakerFloors = .83f;
        [Range(.1f,1)] public float haymakerQuick = .5f;
        [Range(3,30)] public int drumLength = 9;
        [Tooltip("Share of the damage left after the third hit.")]
        [Range(.1f,1)] public float drumLater = .6f;
        [Range(0,100)] public float drumMiss = 40;

        [Header("Feet")]
        [Range(1,16)] public float slipSpeed = 11;
        [Range(.04f,.5f)] public float slipTime = .2f;
        [Tooltip("Seconds in which punches go through.")]
        [Range(0,.5f)] public float slipSafe = .16f;
        [Range(0,100)] public float slipCost = 30;
        [Range(0,3)] public float slipPause = .8f;
        [Range(0,120)] public float slipLess = 50;
        [Tooltip("Share of the normal braking left.")]
        [Range(.05f,1)] public float dozerBrakes = .2f;
        [Range(0,1)] public float dozerFall = .3f;
        [Range(0,100)] public float dozerCost = 25;
        [Tooltip("Share of the speed kept after running someone over.")]
        [Range(0,1)] public float dozerKeeps = .6f;
        [Tooltip("Speed into the ropes that fires you out again.")]
        [Range(1,8)] public float rocketFrom = 3;
        [Range(1,14)] public float rocketSpeed = 8.5f;
        [Range(.2f,4)] public float rocketTime = 1.2f;
        [Range(1,3)] public float rocketPower = 1.25f;
        [Range(.3f,1)] public float rocketPace = .85f;
        [Range(.05f,1)] public float concretePush = .3f;
        [Range(0,5)] public float concreteStands = 1.5f;
        [Range(.2f,1)] public float concretePace = .62f;
        [Range(1,2)] public float featherPace = 1.25f;
        [Range(1,3)] public float featherPush = 1.4f;

        [Header("Guard")]
        [Tooltip("Seconds after raising the guard in which a block is perfect.")]
        [Range(.04f,.5f)] public float perfectWindow = .2f;
        [Range(.1f,3)] public float perfectHold = .4f;
        [Range(0,3)] public float perfectRest = .5f;
        [Tooltip("Seconds the attacker is stunned, open and unable to act.")]
        [Range(0,3)] public float perfectStagger = .75f;
        [Range(0,2)] public float perfectOpen = .6f;
        [Range(0,1)] public float perfectLock = .3f;
        [Tooltip("Push back to the attacker, times that of the punch.")]
        [Range(0,4)] public float bouncyPush = 1.3f;
        [Range(1,4)] public float bouncyCost = 2;
        [Tooltip("Times normal damage when punishing a miss.")]
        [Range(1,4)] public float showboatPower = 2;
        [Tooltip("The rival stays open longer after a miss.")]
        [Range(1,4)] public float showboatOpen = 2;
        [Range(1,75)] public int paybackMost = 20;
        [Range(1,4)] public float paybackBlock = 3;

        [Header("Heart")]
        [Range(1,3)] public float glassPower = 1.5f;
        [Range(20,250)] public int glassHealth = 95;
        [Range(20,250)] public int notDeadHealth = 120;
        [Tooltip("Health after the knockout that did not count.")]
        [Range(1,150)] public int notDeadBack = 35;
        [Range(1,150)] public int corneredHealth = 50;
        [Range(0,120)] public float corneredLess = 45;
        [Range(.5f,6)] public float jackReach = 2.2f;
        [Range(0,14)] public float jackPush = 6;
        [Range(0,8)] public float jackLift = 2;
        [Tooltip("Less force is enough for a fall.")]
        [Range(0,3)] public float jackWeaker = 1;
        [Tooltip("Share of the damage that comes back as health.")]
        [Range(0,1)] public float vampireHeal = .2f;
        [Range(0,40)] public int vampireMiss = 5;
        [Range(0,40)] public int vampireMissJab = 2;

        [Header("Offers")]
        [Tooltip("This many rounds behind always brings a rare card.")]
        [Range(1,9)] public int rareWhenBehind = 3;
        [Tooltip("Seconds in which both see what was chosen.")]
        [Range(0,5)] public float showChoice = 1.1f;
    }

    [System.Serializable]
    public sealed class CombatRules
    {
        // Written once when the game starts. The host's match, the guest's look-ahead and the HUD all read it.
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static CombatRules Now = new CombatRules();

        [Header("Health")]
        [Range(20,250)] public int health = 150;

        [Header("Stamina")]
        [Range(40,300)] public float stamina = 160;
        [Tooltip("Stamina back per second while not punching, guarding or holding.")]
        [Range(1,100)] public float recovery = 52;
        [Tooltip("Seconds without recovery after a jab.")]
        [Range(0,2)] public float jabRest = .26f;
        [Tooltip("Seconds without recovery after any other punch.")]
        [Range(0,2)] public float punchRest = .38f;
        [Tooltip("Extra seconds without recovery after hitting thin air.")]
        [Range(0,2)] public float missRest = .25f;
        [Tooltip("Share of the punch's own cost that comes back when it lands cleanly on a rival who is not on the floor.")]
        [Range(0,1)] public float landedReturn = .4f;
        [Tooltip("Stamina needed to hold the rival.")]
        [Range(0,60)] public float holdMinimum = 8;

        [Header("Guard and counter")]
        [Range(0,60)] public float guardStart = 18;
        [Range(0,60)] public float guardKeep = 5;
        [Tooltip("Stamina per second while guarding.")]
        [Range(0,40)] public float guardDrain = 5.5f;
        [Tooltip("Stamina lost when a punch hits the guard.")]
        [Range(0,60)] public float blockCost = 14;
        [Range(0,2)] public float blockRest = .28f;
        [Tooltip("Seconds of weakness when the guard breaks from exhaustion.")]
        [Range(0,2)] public float guardBreak = .38f;
        [Range(0,30)] public int blockDamage = 3;
        [Range(0,5)] public float blockPush = 1.05f;
        [Tooltip("Extra damage for hitting a rival who just missed.")]
        [Range(0,40)] public int counterDamage = 7;
        [Range(0,5)] public float counterPush = .75f;
        [Tooltip("How directly a fighter must face a punch to block it. 0 blocks from the side, 1 only head-on.")]
        [Range(0,1)] public float guardFacing = .36f;

        [Header("After a miss and after a hit · seconds")]
        [Tooltip("Open to a counter after missing a jab.")]
        [Range(0,2)] public float openAfterJab = .14f;
        [Range(0,2)] public float openAfterPunch = .29f;
        [Range(0,2)] public float openAfterHeavy = .44f;
        [Tooltip("After thin air the arm is busy for this long. The opening above lasts longer than that.")]
        [Range(0,1)] public float lockAfterJab = .06f;
        [Range(0,1)] public float lockAfterPunch = .14f;
        [Range(0,1)] public float lockAfterHeavy = .3f;
        [Tooltip("A miss that stumbles forward faster than this counts as heavy.")]
        [Range(0,10)] public float heavyMiss = 3.5f;
        [Tooltip("The struck fighter cannot act for this long.")]
        [Range(0,.3f)] public float flinchJab = .04f;
        [Range(0,.3f)] public float flinch = .10f;
        [Tooltip("The feet of a struck fighter slide for this long.")]
        [Range(0,1.5f)] public float slideJab = .12f;
        [Range(0,1.5f)] public float slide = .32f;
        [Range(0,1.5f)] public float slideHeavy = .5f;
        [Tooltip("Metres per second lost each second while sliding.")]
        [Range(1,40)] public float slideDrag = 6;
        [Tooltip("Share of the normal steering left while sliding.")]
        [Range(0,1)] public float slideSteering = .3f;
        [Tooltip("Share of the speed towards the punch that a clean hit stops dead.")]
        [Range(0,1)] public float stopping = .8f;
        [Tooltip("How far the upper body goes ahead of the feet when struck.")]
        [Range(0,3)] public float upperBody = 1.4f;

        [Header("Punches")]
        public PunchRules jab = new PunchRules(8,9,.085f,.30f,-.16f,.52f,.28f,.48f,.8f,.95f);
        public PunchRules straight = new PunchRules(15,20,.175f,.52f,0,1,.95f,1,2,.85f);
        public PunchRules hook = new PunchRules(17,28,.19f,.52f,-.16f,1.03f,.74f,1.58f,1.8f,.8f);
        public PunchRules uppercut = new PunchRules(16,26,.185f,.52f,-.24f,.84f,2.85f,1.08f,1.6f,.6f);
        public PunchRules overhand = new PunchRules(22,36,.265f,.68f,.04f,1.28f,.68f,1.32f,3.6f,.75f);
        public PunchRules charged = new PunchRules(28,50,.2f,.80f,.085f,1.58f,1.6f,1.47f,4.2f,.75f);
        public PunchRules running = new PunchRules(17,34,.155f,.58f,.09f,1.19f,1.18f,1.14f,2.6f,1);

        [Header("Charging and combos")]
        [Tooltip("Seconds to hold before an overhand becomes a charged punch.")]
        [Range(.1f,2)] public float chargeTime = .38f;
        [Range(.2f,3)] public float fullCharge = .8f;
        [Tooltip("A charge held longer than this is lost.")]
        [Range(1,3.9f)] public float chargeLimit = 2.6f;
        [Tooltip("Seconds after a hit in which the next combo punch fits.")]
        [Range(.2f,2)] public float comboTime = .64f;
        [Range(1,3)] public int comboLength = 3;
        [Range(1,2)] public float comboSpeed = 1.12f;
        [Tooltip("Fastest step after a rival who is knocked back in the middle of a combo.")]
        [Range(.7f,8)] public float comboStep = 5;
        [Tooltip("Forward speed that turns a straight into a running punch.")]
        [Range(1,8)] public float runningSpeed = 4.5f;
        [Tooltip("Seconds a punch click is remembered while the arm is not free.")]
        [Range(0,1)] public float clickMemory = .45f;
        [Tooltip("The arm comes back this much quicker after a clean hit.")]
        [Range(1,2)] public float landedSpeed = 1.2f;

        [Header("Power of a hit")]
        [Tooltip("Push of every clean hit, before the punch's own push.")]
        [Range(0,8)] public float push = 2.55f;
        [Tooltip("Extra push per health point the rival has lost.")]
        [Range(0,.1f)] public float pushPerDamage = .017f;
        [Range(.1f,1)] public float weakestHit = .3f;
        [Range(1,4)] public float strongestHit = 4;
        [Tooltip("No single punch takes more health than this, whatever the cards say.")]
        [Range(20,150)] public int mostDamage = 75;
        [Tooltip("Damage left when a punch only grazes the side of the body.")]
        [Range(0,1)] public float grazing = .74f;
        [Tooltip("Extra power of a combo punch.")]
        [Range(0,1)] public float comboPower = .08f;
        [Tooltip("The same, for stepping into a combo punch.")]
        [Range(0,1)] public float comboStepPower = .08f;
        [Tooltip("Extra power for stepping into any punch.")]
        [Range(0,1)] public float stepPower = .12f;
        [Range(0,1)] public float fullChargePower = .20f;

        [Header("Limits · however many upgrades and items add up")]
        [Range(.1f,1)] public float leastPower = .7f;
        [Range(1,4)] public float mostPower = 1.55f;
        [Range(.1f,1)] public float leastSpeed = .55f;
        [Range(1,4)] public float mostSpeed = 1.35f;
        [Range(.1f,1)] public float leastWeight = .78f;
        [Range(1,4)] public float mostWeight = 1.46f;
        [Range(.1f,1)] public float leastPush = .44f;
        [Range(1,4)] public float mostPush = 1.65f;
        [Tooltip("Nobody flies faster than this after a punch, whatever the cards are. Metres a second.")]
        [Range(6,17)] public float mostFlight = 14f;

        [Header("Injuries · 0 to 100 per body part")]
        [Tooltip("Injury of the struck part per point of damage.")]
        [Range(0,4)] public float injury = 1.28f;
        [Tooltip("The same for the part it is attached to.")]
        [Range(0,4)] public float injuryBeside = .46f;
        [Range(0,100)] public int worstInjury = 85;
        [Tooltip("Seconds before a part starts to heal.")]
        [Range(0,10)] public float healDelay = 1.25f;
        [Range(0,100)] public float healing = 16;
        [Tooltip("Power lost with a fully injured arm.")]
        [Range(0,1)] public float armPower = .28f;
        [Range(0,1)] public float armSpeed = .2f;
        [Tooltip("Pace lost with a fully injured leg.")]
        [Range(0,1)] public float legPace = .18f;
        [Tooltip("Grip on the floor lost with a fully injured foot.")]
        [Range(0,1)] public float footGrip = .32f;
        [Tooltip("Weight lost with a fully injured chest.")]
        [Range(0,1)] public float chestWeight = .13f;

        [Header("Items")]
        public ItemRules glove = new ItemRules(1.92f,0,1,0,0);
        public ItemRules sledgehammer = new ItemRules(2.12f,4,1.2f,.18f,.12f);
        public ItemRules grapplingHook = new ItemRules(1.92f,0,.9f,0,0);
        public ItemRules springGlove = new ItemRules(2.42f,0,.5f,0,0);

        [Header("Upgrade cards")]
        public CardRules cards = new CardRules();

        [Header("Walking pace · metres per second")]
        [Range(1,8)] public float pace = 5.3f;
        [Range(.5f,8)] public float guardPace = 3.1f;
        [Range(.5f,8)] public float holdPace = 3.6f;
        [Header("Sprint")]
        [Range(1,12)] public float sprintPace = 7.4f;
        [Tooltip("Stamina needed to break into a sprint.")]
        [Range(0,100)] public float sprintStart = 12;
        [Tooltip("Stamina per second while sprinting.")]
        [Range(0,100)] public float sprintDrain = 18;
        [Tooltip("Share of the sideways steering left while sprinting.")]
        [Range(0,1)] public float sprintSide = .5f;

        [Header("Shoulder ram · sprinting into the rival")]
        [Range(1,12)] public float ramSpeed = 4.8f;
        [Tooltip("Impact force per metre per second.")]
        [Range(0,2)] public float ramForce = .62f;
        [Range(0,2)] public float ramPush = .6f;
        [Range(0,40)] public int ramDamage = 5;
        [Range(0,100)] public float ramCost = 15;
        [Tooltip("Seconds in which somebody who was rammed cannot be rammed again.")]
        [Range(0,4)] public float ramPause = 1.2f;
        [Tooltip("Seconds before the one who rams can act again. Longer against a guard.")]
        [Range(0,2)] public float ramRest = .16f;
        [Range(0,2)] public float ramBlocked = .42f;

        [Header("Quick step")]
        [Range(1,14)] public float dashSpeed = 8.5f;
        [Range(.04f,.5f)] public float dashTime = .16f;
        [Range(0,100)] public float dashCost = 18;
        [Tooltip("Seconds from one quick step to the next.")]
        [Range(0,3)] public float dashPause = .55f;

        [Header("Other paces")]
        [Tooltip("Share of the pace left while charging.")]
        [Range(.1f,1)] public float chargePace = .66f;

        [Header("Grabbing")]
        [Range(.5f,4)] public float grabReach = 1.72f;
        [Range(.5f,6)] public float hookGrabReach = 3.5f;
        [Tooltip("A hold tears when the fighters are further apart than this.")]
        [Range(1,5)] public float holdLength = 2.22f;
        [Range(1,8)] public float hookHoldLength = 3.9f;
        [Range(10,200)] public float holdStrength = 71;
        [Tooltip("Times normal strength with the grappling hook.")]
        [Range(1,4)] public float hookStrength = 1.85f;
        [Tooltip("Reach to a handle or rope.")]
        [Range(.5f,4)] public float railReach = 1.92f;
        [Range(.5f,6)] public float hookRailReach = 3.5f;

        [Header("Between rounds · seconds")]
        [Range(.2f,10)] public float getReady = .6f;
        [Range(.5f,10)] public float roundOver = 1.2f;
        [Range(5,60)] public float chooseUpgrade = 12;
        [Tooltip("Rounds after which cards are offered.")]
        [Range(0,32)] public int upgradesPerMatch = 16;
        [Tooltip("The loser of a round always chooses. The winner joins every so many times. 1: both, every time.")]
        [Range(1,16)] public int winnerPicksEvery = 3;

        internal PunchRules Punch(PunchKind kind) => kind switch
        {
            PunchKind.Jab=>jab, PunchKind.Hook=>hook, PunchKind.Uppercut=>uppercut, PunchKind.Overhand=>overhand,
            PunchKind.Charged=>charged, PunchKind.Running=>running, _=>straight
        };
        internal ItemRules Item(Kit kit) => kit switch
        {
            Kit.Hammer=>sledgehammer, Kit.Hook=>grapplingHook, Kit.Spring=>springGlove, _=>glove
        };
    }

    // What a hit looks and sounds like. Nothing here changes the match.
    [System.Serializable]
    public sealed class FeedbackRules
    {
        [Tooltip("Off for now. The sounds are kept for later.")]
        public bool soundEffects = false;
        [Tooltip("Damage from which a hit looks heavy.")]
        [Range(1,60)] public int heavyDamage = 18;
        [Tooltip("Seconds a damage number stays on screen.")]
        [Range(.2f,3)] public float numberTime = 1;
        [Tooltip("Seconds a hit marker stays on screen.")]
        [Range(.05f,1)] public float markerTime = .26f;
        [Tooltip("Camera kick of a heavy hit you take. The player's own camera setting scales it.")]
        [Range(0,3)] public float hurtShake = 1;
        [Tooltip("Seconds a struck body hangs still before it flies. Only on screen.")]
        [Range(0,.15f)] public float hitStop = .04f;
        [Range(0,.2f)] public float hitStopHeavy = .085f;
        [Tooltip("Degrees the view widens in a sprint.")]
        [Range(0,20)] public float sprintView = 7;
        [Tooltip("Camera kick of a hit you land.")]
        [Range(0,3)] public float landedShake = .9f;
    }

    // One number for everything that decides a fight. Two games with the same number follow the same rules.
    internal static class SettingsPrint
    {
        internal static ulong Of(params object[] settings)
        {
            ulong print=14695981039346656037;
            foreach(var item in settings) Add(item,ref print);
            return print;
        }

        static void Add(object item,ref ulong print)
        {
            var fields=item.GetType().GetFields(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance);
            System.Array.Sort(fields,(a,b)=>string.CompareOrdinal(a.Name,b.Name));
            foreach(var field in fields)
            {
                var value=field.GetValue(item);
                if(value is float f) Mix(System.BitConverter.SingleToInt32Bits(f),ref print);
                else if(value is int n) Mix(n,ref print);
                else if(value is bool on) Mix(on?1:0,ref print);
                else if(value is PunchRules || value is ItemRules || value is CardRules) Add(value,ref print);
                else throw new System.NotSupportedException(item.GetType().Name+"."+field.Name);
            }
        }

        static void Mix(int bits,ref ulong print) => print=unchecked((print^(uint)bits)*1099511628211);
    }
}
