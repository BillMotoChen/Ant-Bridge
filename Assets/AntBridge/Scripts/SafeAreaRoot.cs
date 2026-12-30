using UnityEngine;
using Screen = UnityEngine.Device.Screen; // same values on a phone, and correct in the Device Simulator too

namespace AntBridge
{
    /// <summary>Keeps its children away from notches and rounded corners. Use one per Canvas.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaRoot : MonoBehaviour
    {
        private RectTransform rect;
        private Rect lastSafeArea;
        private Vector2 lastScreen;

        private void Awake()
        {
            rect = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreen.x || Screen.height != lastScreen.y) Apply();
        }

        private void Apply()
        {
            lastSafeArea = Screen.safeArea;
            lastScreen = new Vector2(Screen.width, Screen.height);
            if (lastScreen.x <= 0f || lastScreen.y <= 0f) return;

            GetAnchors(lastSafeArea, lastScreen, out Vector2 min, out Vector2 max);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// A safe area bigger than the screen belongs to another device (it can happen right after switching
        /// device in the simulator). Using it would push the UI off the screen, so the full screen is used instead.
        /// </summary>
        public static void GetAnchors(Rect safeArea, Vector2 screen, out Vector2 min, out Vector2 max)
        {
            bool fits = safeArea.width > 0f && safeArea.height > 0f && safeArea.xMin >= 0f && safeArea.yMin >= 0f
                        && safeArea.xMax <= screen.x + 1f && safeArea.yMax <= screen.y + 1f;
            min = fits ? safeArea.min / screen : Vector2.zero;
            max = fits ? Vector2.Min(safeArea.max / screen, Vector2.one) : Vector2.one;
        }
    }
}
