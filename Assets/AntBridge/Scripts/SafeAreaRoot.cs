using UnityEngine;
using Screen = UnityEngine.Device.Screen; // same values on a phone, and correct in the Device Simulator too

namespace AntBridge
{
    /// <summary>Keeps its children away from notches and rounded corners. Place it directly under the Canvas.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaRoot : MonoBehaviour
    {
        private const int FramesBeforeWarning = 30;

        private RectTransform rect;
        private Canvas canvas;
        private Rect lastSafeArea;
        private Vector2 lastScreen, lastCanvas;
        private int mismatchFrames;

        private void Awake()
        {
            rect = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            Apply();
        }

        private void Update()
        {
            Vector2 canvasSize = canvas.pixelRect.size;
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreen.x || Screen.height != lastScreen.y || canvasSize != lastCanvas) Apply();
            if (Application.isEditor) WarnAboutSecondSimulator();
        }

        private void Apply()
        {
            lastSafeArea = Screen.safeArea;
            lastScreen = new Vector2(Screen.width, Screen.height);
            lastCanvas = canvas.pixelRect.size;
            if (lastScreen.x <= 0f || lastScreen.y <= 0f) return;

            // A safe area that belongs to another screen would push the UI out of view, so use the full screen then.
            bool isUsable = IsSameSize(lastScreen, lastCanvas) && lastSafeArea.width > 0f && lastSafeArea.height > 0f
                            && lastSafeArea.xMax <= lastScreen.x + 1f && lastSafeArea.yMax <= lastScreen.y + 1f;
            rect.anchorMin = isUsable ? lastSafeArea.min / lastScreen : Vector2.zero;
            rect.anchorMax = isUsable ? Vector2.Min(lastSafeArea.max / lastScreen, Vector2.one) : Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static bool IsSameSize(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) <= 1f && Mathf.Abs(a.y - b.y) <= 1f;

        // With two Simulator tabs open, Unity can report the safe area of the hidden one. This cannot happen on a phone.
        private void WarnAboutSecondSimulator()
        {
            mismatchFrames = IsSameSize(lastScreen, lastCanvas) ? 0 : mismatchFrames + 1;
            if (mismatchFrames == FramesBeforeWarning)
                Debug.LogWarning($"The safe area is for a {lastScreen.x}x{lastScreen.y} screen, but the game is drawn at {lastCanvas.x}x{lastCanvas.y}. " +
                                 "Close the extra Simulator tab, then press Play again.", this);
        }
    }
}
