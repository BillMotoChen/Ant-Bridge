using System;

namespace AntBridge
{
    /// <summary>
    /// Everything that is saved about the player. A new public field shows up in the debug menu by itself.
    /// Until the prototype is finished the version stays 1 and fields may change freely.
    /// </summary>
    [Serializable]
    public class PlayerData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int level = 1; // the level to play next, counted from 1

        public bool musicOn = true;
        public bool soundOn = true;
        public string language = ""; // en, zh-Hant, zh-Hans or ja; empty follows the phone

        // Only Wallet changes these. The numbers a new player starts with are in EconomySettings.
        public bool hasStartGift;
        public int lives;
        public int coins;
        public int goldenAnts;
        public long lifeTimerStart; // UTC time in ticks when the countdown for the next life began; 0 = no countdown

        public bool hasSeenGoldenAnt; // the tip was shown
        public bool hasUsedGoldenAnt; // the first use is free
    }
}
