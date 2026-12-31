namespace AntBridge
{
    /// <summary>Loads and saves the player's data. The game only knows this, not the plugin behind it.</summary>
    public interface ISaveService
    {
        PlayerData Load();
        void Save(PlayerData data);
    }
}
