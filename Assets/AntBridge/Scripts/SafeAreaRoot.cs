using UnityEngine;

namespace AntBridge
{
    /// <summary>Keeps its children away from notches and rounded corners. Use one per Canvas.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaRoot : MonoBehaviour
    {
        private RectTransform rect;
        private Rect lastSafeArea;
        private Vector2Int lastScreen;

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
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (lastScreen.x <= 0 || lastScreen.y <= 0) return;

            rect.anchorMin = new Vector2(lastSafeArea.xMin / lastScreen.x, lastSafeArea.yMin / lastScreen.y);
            rect.anchorMax = new Vector2(lastSafeArea.xMax / lastScreen.x, lastSafeArea.yMax / lastScreen.y);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
