namespace AntBridge
{
    /// <summary>The scene that holds the player data right now: Home or the game.</summary>
    public interface IPlayerSession
    {
        PlayerData Player { get; }
        Wallet Wallet { get; }
        int LevelCount { get; }
        int CurrentLevel { get; }

        void SavePlayer();

        /// <summary>Makes the game use the sound and language choices in the player data, and shows its lives and coins.</summary>
        void ApplySettings();

        /// <summary>Shows the level in the player data: starts it in the game, updates the number on Home.</summary>
        void StartSavedLevel();
    }
}
