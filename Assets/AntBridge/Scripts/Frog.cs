using PrimeTween;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Sits where a bridge should be, until it has eaten. Then it hops into the water.</summary>
    public class Frog : MonoBehaviour
    {
        [Tooltip("The model. It breathes while the frog waits.")]
        [SerializeField] private Transform body;
        [SerializeField, Min(0f)] private float breathSpeed = 3f;
        [SerializeField, Range(0f, 0.2f)] private float breathSize = 0.03f;
        [Tooltip("The frog bounces when it eats or is tapped.")]
        [SerializeField] private ShakeSettings bounce = new(new Vector3(0.12f, -0.15f, 0.12f), 0.25f, 8f);

        [Header("Leaving")]
        [SerializeField] private Vector3 jump = new(2.6f, 0f, 0.4f);
        [SerializeField, Min(0f)] private float jumpHeight = 1.4f;
        [SerializeField, Min(0.1f)] private float jumpTime = 0.6f;

        private Vector3 start;
        private float leaveTime; // 0 = still sitting

        public bool IsGone => leaveTime >= jumpTime;

        /// <summary>Call after taking the frog from the pool.</summary>
        public void Setup()
        {
            start = transform.position;
            leaveTime = 0f;
        }

        public void Bounce()
        {
            Tween.CompleteAll(onTarget: transform);
            Tween.PunchScale(transform, bounce);
        }

        public void Leave()
        {
            Tween.CompleteAll(onTarget: transform);
            leaveTime = 0.0001f;
        }

        private void Update()
        {
            float breath = Mathf.Sin(Time.time * breathSpeed) * breathSize;
            body.localScale = new Vector3(1f - breath, 1f + breath, 1f - breath);
            if (leaveTime <= 0f || IsGone) return;

            leaveTime += Time.deltaTime;
            float progress = Mathf.Clamp01(leaveTime / jumpTime);
            transform.position = start + jump * progress + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * jumpHeight);
            transform.localScale = Vector3.one * Mathf.Clamp01((1f - progress) * 3f); // sinks at the end
        }
    }
}
