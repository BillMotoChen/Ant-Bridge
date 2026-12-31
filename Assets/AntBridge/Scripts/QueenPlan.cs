using UnityEngine;

namespace AntBridge
{
    /// <summary>The queen's speech bubble: one sign for each bridge she needs, checked when it stands, and her new house.</summary>
    public class QueenPlan : MonoBehaviour
    {
        [Tooltip("One picture for each bridge, near to far.")]
        [SerializeField] private SpriteRenderer[] bridges;
        [SerializeField] private Sprite missing;
        [SerializeField] private Sprite ready;

        public void ShowBridge(int bridge, bool isReady)
        {
            if (bridge < bridges.Length) bridges[bridge].sprite = isReady ? ready : missing;
        }
    }
}
