using UnityEngine;

namespace AntBridge
{
    /// <summary>All numbers of lives, coins and items. Change them in the Inspector, no code needed.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Economy Settings")]
    public class EconomySettings : ScriptableObject
    {
        [Header("A new player starts with")]
        [Min(0)] public int startCoins = 200;
        [Min(0)] public int startGoldenAnts = 2;

        [Header("Lives")]
        [Tooltip("Lives come back by themselves up to this number. Bought or won lives can go above it.")]
        [Min(1)] public int maxLives = 5;
        [Min(0.1f)] public float minutesPerLife = 7f;
        [Tooltip("Coins for one more life.")]
        [Min(0)] public int lifePrice = 50;

        [Header("Coins")]
        [Tooltip("Coins for winning a level.")]
        [Min(0)] public int winReward = 20;
        [Tooltip("Coins for taking back one move.")]
        [Min(0)] public int undoPrice = 10;

        [Header("Golden ants")]
        [Tooltip("The button appears from this level on.")]
        [Min(1)] public int goldenAntLevel = 7;
        [Tooltip("Coins for one use when the player has none left.")]
        [Min(0)] public int goldenAntPrice = 100;
        [Tooltip("Text table key of the sentence that explains them once.")]
        public string goldenAntTip = "tip_golden";
        public Sprite goldenAntPicture;
    }
}
