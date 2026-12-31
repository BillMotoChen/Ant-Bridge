using PrimeTween;
using UnityEngine;

namespace AntBridge
{
    /// <summary>A short message that pops up and goes away by itself. It never blocks taps.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class Toast : MonoBehaviour
    {
        [SerializeField] private TweenSettings<float> appear = new(0.7f, 1f, 0.25f, Ease.OutBack);
        [SerializeField] private float visibleTime = 1.2f;
        [SerializeField] private TweenSettings<float> disappear = new(1f, 0f, 0.25f);

        private CanvasGroup group;
        private Sequence sequence;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        private void OnDisable() => sequence.Stop();

        /// <summary>Starts over when the message is already on screen.</summary>
        public void Show()
        {
            sequence.Stop();
            group.alpha = 1f;
            sequence = Sequence.Create(Tween.Scale(transform, appear))
                .ChainDelay(visibleTime)
                .Chain(Tween.Alpha(group, disappear));
        }
    }
}
