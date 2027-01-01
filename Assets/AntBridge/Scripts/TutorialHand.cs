using PrimeTween;
using UnityEngine;

namespace AntBridge
{
    /// <summary>A finger that points at the next thing to tap: a button, or what the level data says.</summary>
    public class TutorialHand : MonoBehaviour
    {
        [SerializeField] private LevelBoard board;
        [SerializeField] private Camera boardCamera;
        [Tooltip("The finger picture. Its pivot is placed on the target.")]
        [SerializeField] private RectTransform hand;

        [Tooltip("Seconds to wait before pointing at a new place.")]
        [SerializeField, Min(0f)] private float delay = 0.5f;
        [Tooltip("The pressing movement, repeated forever.")]
        [SerializeField] private TweenSettings<Vector3> press =
            new(Vector3.one, Vector3.one * 0.82f, 0.4f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);

        private Vector3 target;
        private float waited;

        /// <summary>A button to point at from above. It comes before everything on the board. Null for none.</summary>
        public RectTransform Button { get; set; }

        private void Awake() => hand.gameObject.SetActive(false);

        private void LateUpdate()
        {
            Vector3 point;
            bool hasTarget = true;
            if (Button != null) point = Button.TransformPoint(new Vector3(Button.rect.center.x, Button.rect.yMax));
            else hasTarget = board.TryGetTutorialPoint(out point);
            if (!hasTarget || point != target)
            {
                Hide();
                target = point;
                waited = 0f;
                return;
            }

            waited += Time.deltaTime;
            if (waited < delay) return;
            hand.position = Button != null ? target : (Vector2)boardCamera.WorldToScreenPoint(target); // overlay canvas: position = pixels
            hand.localRotation = Quaternion.Euler(0f, 0f, Button != null ? 180f : 0f);
            if (hand.gameObject.activeSelf) return;
            hand.gameObject.SetActive(true);
            Tween.Scale(hand, press);
        }

        private void Hide()
        {
            if (!hand.gameObject.activeSelf) return;
            Tween.StopAll(onTarget: hand);
            hand.gameObject.SetActive(false);
        }
    }
}
