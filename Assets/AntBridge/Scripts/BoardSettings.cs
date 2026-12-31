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
    }
}
