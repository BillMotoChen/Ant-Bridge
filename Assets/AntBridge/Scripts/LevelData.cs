using System;
using System.Collections.Generic;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Everything that makes one level different. One file per level; all levels share the Game scene.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Level")]
    public class LevelData : ScriptableObject
    {
        [Serializable]
        public class Lane
        {
            [Tooltip("Squads of 6 ants. The first one is at the front.")]
            public List<AntType> squads = new();
        }

        [Serializable]
        public class FoodLine
        {
            [Tooltip("Piles of 6 food. The first one is at the front and blocks the ones behind it.")]
            public List<AntType> piles = new();
        }

        [Serializable]
        public class Island
        {
            [Tooltip("Food lines from left to right. Leave empty for an island that is only decoration.")]
            public List<FoodLine> foodLines = new();
            [Tooltip("Optional prefab placed on the island.")]
            public GameObject decoration;
        }

        [SerializeField, Range(1, 3)] private int slotCount = 3;
        [Tooltip("Lanes from left to right, 3 at most.")]
        [SerializeField] private List<Lane> lanes = new();
        [Tooltip("Islands from near to far. A bridge connects each one to the one before it.")]
        [SerializeField] private List<Island> islands = new();

        public int SlotCount => slotCount;
        public IReadOnlyList<Lane> Lanes => lanes;
        public IReadOnlyList<Island> Islands => islands;

        /// <summary>Bridges are only needed up to the farthest island that has food.</summary>
        public int BridgeCount
        {
            get
            {
                for (int i = islands.Count; i > 0; i--)
                    if (islands[i - 1].foodLines.Count > 0) return i;
                return 0;
            }
        }
    }
}
