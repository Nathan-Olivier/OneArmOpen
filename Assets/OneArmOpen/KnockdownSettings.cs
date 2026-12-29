using UnityEngine;

namespace OneArmOpen
{
    // One host profile, like RubberBonesSettings. The host's values decide the match.
    [CreateAssetMenu(menuName="One Arm Open/Knockdown settings")]
    public sealed class KnockdownSettings : ScriptableObject
    {
        public KnockdownRules rules = new KnockdownRules();
    }

    [System.Serializable]
    public sealed class KnockdownRules
    {
        [Header("What it takes to stagger or fall · impact force")]
        [Range(2,6)] public float staggerForce = 3.1f;
        [Range(3,9)] public float fallForce = 5.35f;
        [Tooltip("Counts as a severe knockdown, and breaks a hold on a rail or rope.")]
        [Range(5,12)] public float severeForce = 7.6f;
        [Range(.2f,2)] public float staggerTime = .75f;
        [Tooltip("How much easier a staggered fighter falls.")]
        [Range(0,2)] public float staggerWeakness = .5f;
        [Tooltip("Seconds a held fighter can be pulled fully off balance before falling.")]
        [Range(.1f,2)] public float tripTime = .42f;

        [Header("Stun · 0 to 100")]
        [Tooltip("Damage up to this amount adds no stun.")]
        [Range(0,15)] public int stunFreeDamage = 6;
        [Range(0,4)] public float stunPerDamage = 1.5f;
        [Range(0,3)] public float headStun = 1.6f;
        [Range(0,3)] public float bodyStun = .8f;
        [Range(0,3)] public float limbStun = .4f;
        [Range(0,4)] public float stunDelay = .9f;
        [Range(1,60)] public float stunFade = 14;
        [Tooltip("How much easier a fully stunned fighter falls.")]
        [Range(0,3)] public float stunWeakness = 1.2f;
        [Tooltip("Most stun a fighter can still have after getting up.")]
        [Range(0,90)] public float stunAfterStanding = 25;

        [Header("Recovery challenge")]
        [Range(3,15)] public float recoverTime = 6;
        [Range(1,40)] public int minPresses = 4;
        [Range(1,60)] public int maxPresses = 15;
        [Tooltip("A minor fall with no stun.")]
        [Range(1,40)] public int fallPresses = 6;
        [Range(0,30)] public int severityPresses = 5;
        [Range(0,30)] public int stunPresses = 5;
        [Tooltip("Added for each earlier knockdown in the same round.")]
        [Range(0,10)] public int repeatPresses = 2;
        [Tooltip("Faster presses than this never count.")]
        [Range(.04f,.5f)] public float pressInterval = .12f;
        [Tooltip("Presses per second earned by the hold-to-recover option.")]
        [Range(1,10)] public float holdRate = 4.4f;
        [Range(.2f,3)] public float riseTime = .5f;
        [Range(0,6)] public float protection = 2.1f;
        [Tooltip("After standing, ignore the overhand button for this long.")]
        [Range(0,1)] public float buttonPause = .35f;
        [Tooltip("Share of normal damage taken on the floor.")]
        [Range(0,1)] public float floorDamage = .4f;

        [Header("Wrestling")]
        [Range(1,10)] public float maxHold = 3.2f;
        [Tooltip("A tired arm must recover to this many seconds before holding the rival again.")]
        [Range(0,5)] public float regrabHold = 1.6f;
        [Range(0,40)] public float holdStamina = 9;
        [Range(0,40)] public float dragStamina = 14;
        [Range(.2f,1)] public float dragPace = .62f;
        [Tooltip("Sideways pull on the rival when the holder turns.")]
        [Range(0,60)] public float leverage = 30;
        [Range(0,60)] public float maxLeverage = 23;

        [Header("Throws")]
        [Range(.2f,2)] public float throwPower = 1;
        [Range(0,60)] public float lightThrowStamina = 14;
        [Range(0,100)] public float heavyThrowStamina = 44;
        [Tooltip("Strength of a throw with an empty stamina bar.")]
        [Range(0,1)] public float tiredThrow = .5f;
        [Tooltip("Seconds a thrown rival is open to a counter, after the weakest and the strongest throw.")]
        [Range(0,2)] public float lightThrowOpen = .35f;
        [Range(0,2)] public float heavyThrowOpen = .75f;
        [Tooltip("Share of that time in which they cannot act either.")]
        [Range(0,1)] public float throwDaze = .7f;
        [Tooltip("A limp body sliding slower than this stops at the rim.")]
        [Range(0,5)] public float rimCatchSpeed = 1.3f;
    }
}
