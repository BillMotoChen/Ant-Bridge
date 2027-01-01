using PrimeTween;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Speeds and animation feel. Change the numbers in the Inspector, no code needed.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Board Settings")]
    public class BoardSettings : ScriptableObject
    {
        [Header("Walking")]
        [Min(0.1f)] public float walkSpeed = 6.5f;
        [Tooltip("Seconds between one ant and the next when a squad walks in a line.")]
        [Min(0f)] public float antInterval = 0.13f;
        [Min(1f)] public float turnSpeed = 720f;

        [Header("Ant size")]
        [Min(0.1f)] public float standScale = 0.78f;
        [Min(0.1f)] public float bridgeScale = 0.98f;
        [Tooltip("The little ant that shows which color comes next in a lane.")]
        [Min(0.1f)] public float nextAntScale = 0.55f;

        [Header("Food that grows back")]
        [Tooltip("The pile behind moves to the front.")]
        public TweenSettings foodMove = new(0.35f, Ease.InOutQuad);
        [Tooltip("The new pile grows at the back.")]
        public TweenSettings foodGrow = new(0.4f, Ease.OutBack);
        [Tooltip("Seconds between one food and the next while a pile grows.")]
        [Min(0f)] public float foodGrowInterval = 0.05f;
        [Tooltip("The little food that shows what grows next.")]
        [Min(0.1f)] public float nextFoodScale = 0.75f;

        [Header("Huge food")]
        [Tooltip("The food rises while the ants step under it.")]
        public TweenSettings lift = new(0.45f, Ease.OutBack);
        [Tooltip("Height of the bottom of the food above the ground while it is carried.")]
        [Min(0f)] public float liftHeight = 1.1f;

        [Header("Honey")]
        [Tooltip("The honey that spreads over a bridge.")]
        public TweenSettings honeySpread = new(0.5f, Ease.OutBack);

        [Header("Lost squad")]
        [Tooltip("Flag and speech bubble of a squad that waits to be rescued.")]
        public GameObject helpSign;

        [Header("Mystery squad")]
        [Tooltip("Ant with a box on its head, shown until the squad is at the front.")]
        public Ant mysteryAnt;
        [Tooltip("The box that flies off.")]
        public GameObject mysteryBox;
        public TweenSettings boxFly = new(0.4f, Ease.OutQuad);
        [Tooltip("The box flies up and away from the camera by this much, so it rises on the screen.")]
        [Min(0f)] public float boxFlyHeight = 1.8f;

        [Header("Queen")]
        public Ant queen;
        public GameObject queenHome;
        [Min(0.1f)] public float queenScale = 1.4f;
        [Tooltip("Speech bubble that shows which bridges she still needs.")]
        public QueenPlan queenPlan;

        [Header("Golden ants")]
        [Tooltip("The squad of the item button. It only builds bridges, because no food belongs to this color.")]
        public AntType goldenAnt;
        [Tooltip("Their waiting place pops up on the shore.")]
        public TweenSettings trayAppear = new(0.3f, Ease.OutBack);

        [Header("Frog")]
        public Frog frog;
        [Tooltip("Speech bubble behind the food it wants.")]
        public GameObject frogWish;
        [Tooltip("Food flying into its mouth.")]
        public TweenSettings feed = new(0.25f, Ease.InQuad);

        [Header("Feedback")]
        [Tooltip("How high the ants of the selected squad jump.")]
        [Min(0f)] public float selectedHop = 0.25f;
        [Tooltip("Food jumping onto an ant's head.")]
        public TweenSettings pickUp = new(0.18f, Ease.OutBack);
        [Tooltip("The house bounces each time food arrives.")]
        public ShakeSettings houseBounce = new(new Vector3(0.06f, -0.08f, 0.06f), 0.2f, 6f);
        [Tooltip("Shown when a tap is not allowed.")]
        public ShakeSettings notAllowed = new(new Vector3(0.18f, 0f, 0f), 0.3f, 12f);
        [Min(0f)] public float winDelay = 0.6f;
        [Tooltip("Seconds between the last movement and the stuck window.")]
        [Min(0f)] public float stuckDelay = 0.6f;
    }
}
