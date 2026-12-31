using System;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Saves with Easy Save 3. The only script that may call ES3.</summary>
    public class EasySaveService : ISaveService
    {
        private const string FilePath = "player.es3";
        private const string Key = "player";

        private bool isReadOnly; // the file comes from a newer version of the game, so leave it alone

        public PlayerData Load()
        {
            PlayerData data;
            try
            {
                data = Read();
                if (ES3.FileExists(FilePath)) ES3.CreateBackup(FilePath);
            }
            catch (Exception error)
            {
                Debug.LogError("[Ant Bridge] The save file cannot be read, trying the backup. " + error);
                data = ReadBackup();
            }

            isReadOnly = data.version > PlayerData.CurrentVersion;
            return data;
        }

        public void Save(PlayerData data)
        {
            if (!isReadOnly) ES3.Save(Key, data, FilePath);
        }

        private static PlayerData Read() => ES3.Load(Key, FilePath, defaultValue: new PlayerData());

        private static PlayerData ReadBackup()
        {
            try
            {
                if (ES3.RestoreBackup(FilePath)) return Read();
            }
            catch (Exception error)
            {
                Debug.LogError("[Ant Bridge] The backup cannot be read either, starting over. " + error);
            }

            ES3.DeleteFile(FilePath);
            return new PlayerData();
        }
    }
}
