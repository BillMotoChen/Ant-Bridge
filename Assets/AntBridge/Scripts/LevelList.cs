using System.Collections.Generic;
using UnityEngine;

namespace AntBridge
{
    /// <summary>All levels in playing order. Drag a level here to add it to the game.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Level List")]
    public class LevelList : ScriptableObject
    {
        [SerializeField] private List<LevelData> levels = new();

        [Tooltip("Window that explains something new. Which levels show it is set in the level files.")]
        [SerializeField] private TipWindow tipWindow;

        public TipWindow TipWindow => tipWindow;
        public int Count => levels.Count;
        public LevelData Get(int index) => levels[index];
    }
}
