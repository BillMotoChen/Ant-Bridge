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
            [Tooltip("Mystery squads: places in the list above, counted from 0. They wear a box that hides their color until they are at the front.")]
            public List<int> mysterySquads = new();
        }

        [Serializable]
        public class FoodLine
        {
            [Tooltip("Piles of 6 food. The first one is at the front and blocks the ones behind it. " +
                     "Two fit on the island; with more, a new pile grows each time the front one is taken.")]
            public List<FoodType> piles = new();
        }

        [Serializable]
        public class Island
        {
            [Tooltip("Food lines from left to right. Leave empty for an island that is only decoration.")]
            public List<FoodLine> foodLines = new();
            [Tooltip("Optional prefab placed on the island.")]
            public GameObject decoration;
            [Tooltip("Optional lost squad in the middle of the island. It joins a free slot as soon as bridges reach it. Use two food lines or none next to it.")]
            public AntType lostSquad;
            [Tooltip("Optional frog that sits where the bridge to this island should be. It leaves when it gets a pile of this food from an island before it. " +
                     "Not for the first island, and not for huge food or honey.")]
            public FoodType frogFood;
        }

        public enum TapTarget { Lane, BridgeSite, RecallButton }

        [Serializable]
        public class TutorialStep
        {
            public TapTarget target;
            [Tooltip("Which lane or bridge, counted from 0.")]
            [Min(0)] public int index;
            [Tooltip("Only for a bridge site: the squad that becomes the bridge.")]
            public AntType squad;
        }

        [SerializeField, Range(1, 3)] private int slotCount = 3;
        [Tooltip("Lanes from left to right, 3 at most.")]
        [SerializeField] private List<Lane> lanes = new();
        [Tooltip("Islands from near to far. A bridge connects each one to the one before it.")]
        [SerializeField] private List<Island> islands = new();

        [Tooltip("The queen moves to a new house on the last island. The level is won when all food is home and every bridge stands, so she can cross.")]
        [SerializeField] private bool queenMoves;

        [Header("Something new")]
        [Tooltip("Text table key of the sentence shown before the level starts. Leave empty for no tip.")]
        [SerializeField] private string tipText;
        [SerializeField] private Sprite tipPicture;

        [Tooltip("Taps the finger teaches, in order. Other taps do nothing until they are done. Leave empty for no tutorial.")]
        [SerializeField] private List<TutorialStep> tutorial = new();

        public int SlotCount => slotCount;
        public IReadOnlyList<Lane> Lanes => lanes;
        public IReadOnlyList<Island> Islands => islands;
        public bool QueenMoves => queenMoves;
        public string TipText => tipText;
        public Sprite TipPicture => tipPicture;
        public IReadOnlyList<TutorialStep> Tutorial => tutorial;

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
