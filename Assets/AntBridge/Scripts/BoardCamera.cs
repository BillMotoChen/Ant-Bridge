using UnityEngine;

namespace AntBridge
{
    /// <summary>
    /// Keeps the camera angle fixed and moves it so the whole map fits inside the play area,
    /// which is the empty space between the top and bottom buttons.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BoardCamera : MonoBehaviour
    {
        [Tooltip("Empty UI rectangle between the top and bottom buttons.")]
        [SerializeField] private RectTransform playArea;

        [Tooltip("The part of the map that must always be visible (yellow box in the Scene view).")]
        [SerializeField] private Bounds board = new(new Vector3(0f, 0.6f, 0.2f), new Vector3(10f, 1.2f, 20.6f));

        private readonly Vector3[] corners = new Vector3[4];
        private Camera cam;
        private Rect lastArea;
        private Vector2Int lastScreen;

        private void Awake() => cam = GetComponent<Camera>();

        private void LateUpdate()
        {
            // Overlay canvas: world corners are screen pixels.
            playArea.GetWorldCorners(corners);
            Rect area = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            if (area == lastArea && Screen.width == lastScreen.x && Screen.height == lastScreen.y) return;

            lastArea = area;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            Fit(cam, area, lastScreen);
        }

        /// <summary>Moves the camera to the closest spot where the board fits inside the area (in pixels).</summary>
        public void Fit(Camera target, Rect area, Vector2 screen)
        {
            if (screen.x <= 0f || screen.y <= 0f || area.width <= 0f || area.height <= 0f) return;

            // Slope of each side of the visible area, seen from the camera.
            float tanY = Mathf.Tan(target.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanX = tanY * screen.x / screen.y;
            float right = tanX * (2f * area.xMax / screen.x - 1f);
            float left = tanX * (1f - 2f * area.xMin / screen.x);
            float top = tanY * (2f * area.yMax / screen.y - 1f);
            float bottom = tanY * (1f - 2f * area.yMin / screen.y);

            // The tightest corner of the board against each side.
            Quaternion rotation = target.transform.rotation;
            Quaternion toCamera = Quaternion.Inverse(rotation);
            float r = float.MinValue, l = float.MinValue, t = float.MinValue, b = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var side = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                Vector3 p = toCamera * (board.center + Vector3.Scale(board.extents, side));
                r = Mathf.Max(r, p.x - right * p.z);
                l = Mathf.Max(l, -p.x - left * p.z);
                t = Mathf.Max(t, p.y - top * p.z);
                b = Mathf.Max(b, -p.y - bottom * p.z);
            }

            // Use the farther of the two distances, then center the board in the space left over.
            float z = Mathf.Min(-(r + l) / (right + left), -(t + b) / (top + bottom));
            float x = ((r + right * z) - (l + left * z)) * 0.5f;
            float y = ((t + top * z) - (b + bottom * z)) * 0.5f;
            target.transform.position = rotation * new Vector3(x, y, z);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(board.center, board.size);
        }
    }
}
