using System.Collections.Generic;
using PrimeTween;
using UnityEngine;

namespace AntBridge
{
    /// <summary>One ant: walks along points, carries food, lies down as part of a bridge.</summary>
    public class Ant : MonoBehaviour
    {
        // Ants lean toward the camera so their faces can be seen from above. 90 = lying on its back.
        private const float StandLean = 30f;
        private const float LieLean = 90f;
        private const float FadeTime = 0.1f;
        private const float HopSpeed = 9f;
        private const float ScaleSpeed = 5f;

        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int Walking = Animator.StringToHash("Walk");
        private static readonly int CarryWalk = Animator.StringToHash("CarryWalk");
        private static readonly int Bridge = Animator.StringToHash("Bridge");
        private static readonly int Cheer = Animator.StringToHash("Cheer");

        [SerializeField] private Animator animator;
        [SerializeField] private Transform carrySocket;

        private readonly List<Vector3> points = new();
        private BoardSettings settings;
        private Transform food;
        private Vector3 ground;
        private int nextPoint, animationState;
        private bool isCarrying;
        private float delay, yaw, targetYaw, lean, targetLean, standScale, scale, targetScale, hopTime;

        public bool IsWalking => nextPoint < points.Count;
        public bool IsSelected { get; set; }
        public bool IsGone => scale <= 0f;

        /// <summary>Call after taking the ant from the pool.</summary>
        public void Setup(BoardSettings boardSettings, Vector3 position, float size)
        {
            settings = boardSettings;
            ground = position;
            points.Clear();
            nextPoint = 0;
            delay = hopTime = 0f;
            food = null;
            isCarrying = false;
            IsSelected = false;
            yaw = targetYaw = 180f;
            lean = targetLean = StandLean;
            standScale = scale = targetScale = size;
            animationState = Idle;
            animator.Play(Idle, 0, Random.value); // a random start keeps ants from moving in unison
            ApplyPose();
        }

        public void Walk(List<Vector3> path, float startDelay)
        {
            points.Clear();
            points.AddRange(path);
            nextPoint = 0;
            delay = startDelay;
        }

        public void LieDown()
        {
            targetLean = LieLean;
            targetYaw = 180f;
            targetScale = settings.bridgeScale;
            Play(Bridge);
        }

        /// <summary>Jumps with its arms up until it starts to walk.</summary>
        public void Jump() => Play(Cheer);

        /// <summary>Puts the ant straight into the lying pose, without moving there first.</summary>
        public void LieDownAtOnce()
        {
            LieDown();
            lean = targetLean;
            scale = targetScale;
            ApplyPose();
        }

        public void PickUp(Transform item)
        {
            food = item;
            food.SetParent(carrySocket, true);
            Tween.LocalPosition(food, new TweenSettings<Vector3>(Vector3.zero, settings.pickUp));
            RaiseArms();
        }

        /// <summary>Lets go of the food. It stays where it is, as a child of the given object.</summary>
        public Transform PutDown(Transform newParent)
        {
            Transform item = food;
            item.SetParent(newParent, true);
            food = null;
            isCarrying = false;
            Play(Idle);
            return item;
        }

        /// <summary>Carries something that several ants hold together, so it is not attached to this ant.</summary>
        public void RaiseArms()
        {
            isCarrying = true;
            Play(CarryWalk);
        }

        private void Update()
        {
            float time = Time.deltaTime;
            if (IsWalking) Move(time);

            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, settings.turnSpeed * time);
            lean = Mathf.MoveTowards(lean, targetLean, settings.turnSpeed * 0.5f * time);
            scale = Mathf.MoveTowards(scale, targetScale, ScaleSpeed * time);
            hopTime = IsSelected && !IsWalking ? hopTime + time : 0f;
            ApplyPose();
        }

        private void Move(float time)
        {
            if (delay > 0f)
            {
                delay -= time;
                return;
            }

            targetLean = StandLean;
            targetScale = standScale;
            Play(isCarrying ? CarryWalk : Walking);

            float distance = settings.walkSpeed * time;
            while (distance > 0f && IsWalking)
            {
                Vector3 step = points[nextPoint] - ground;
                if (step.x * step.x + step.z * step.z > 0.0001f) targetYaw = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
                float length = step.magnitude;
                if (length <= distance)
                {
                    ground = points[nextPoint++];
                    distance -= length;
                }
                else
                {
                    ground += step * (distance / length);
                    distance = 0f;
                }
            }

            if (IsWalking) return;
            targetYaw = 180f;
            if (!isCarrying) Play(Idle);
        }

        private void ApplyPose()
        {
            float hop = hopTime > 0f ? Mathf.Abs(Mathf.Sin(hopTime * HopSpeed)) * settings.selectedHop : 0f;
            transform.SetPositionAndRotation(ground + Vector3.up * hop,
                Quaternion.AngleAxis(lean, Vector3.right) * Quaternion.AngleAxis(yaw, Vector3.up));
            transform.localScale = Vector3.one * scale;
        }

        /// <summary>Shrinks to nothing (entering the house).</summary>
        public void Shrink() => targetScale = 0f;

        private void Play(int state)
        {
            if (animationState == state) return;
            animationState = state;
            animator.CrossFadeInFixedTime(state, FadeTime);
        }
    }
}
