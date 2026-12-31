using UnityEngine;

namespace AntBridge
{
    /// <summary>One ant color. Adding a color = adding one of these files.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Ant Type")]
    public class AntType : ScriptableObject
    {
        [SerializeField] private Ant antPrefab;

        public Ant AntPrefab => antPrefab;
    }
}
