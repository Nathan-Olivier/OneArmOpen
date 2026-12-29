using UnityEngine;

namespace OneArmOpen
{
    // One host profile. Editing the asset in Play Mode tunes the running solver.
    [CreateAssetMenu(menuName="One Arm Open/Rubber Bones settings")]
    public sealed class RubberBonesSettings : ScriptableObject
    {
        public RubberDrives drives = new RubberDrives();
    }

    [System.Serializable]
    public sealed class RubberDrives
    {
        [Header("Footwork · metres and seconds")]
        [Range(6,60)] public float braking = 28f;
        [Range(18,120)] public float acceleration = 55f;
        [Range(.09f,.22f)] public float runningStep = .13f;
        [Range(.08f,.32f)] public float stepLift = .22f;
        [Range(.08f,.26f)] public float catchThreshold = .142f;
        [Range(.025f,.12f)] public float weightShift = .078f;
        [Header("Balance and turns")]
        [Range(50,145)] public float recovery = 65;
        [Range(7,21)] public float recoveryDamping = 8.5f;
        [Range(55,265)] public float hipSpring = 128;
        [Range(110,520)] public float torsoSpring = 310;
        [Range(8,36)] public float punchTwist = 25;
        [Range(.35f,1.6f)] public float inertia = 1;
        [Header("Joint drives · spring and damping ratio")]
        [Range(70,600)] public float neck = 190;
        [Range(130,820)] public float core = 395;
        [Range(400,2200)] public float arm = 1450;
        [Range(300,1800)] public float legs = 890;
        [Range(.45f,1.1f)] public float damping = .70f;
        [Tooltip("Higher values allow more stretch under load.")]
        [Range(.1f,4)] public float compliance = 1;
        [Range(2,8)] public int iterations = 4;
    }
}
