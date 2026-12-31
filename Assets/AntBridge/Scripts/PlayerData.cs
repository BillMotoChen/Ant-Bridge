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
    }
}
