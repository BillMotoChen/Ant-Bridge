using System;
using System.Collections.Generic;
using UnityEngine;

namespace AntBridge
{
    /// <summary>All text shown to players. English only for now; other languages can be added here later.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Text Table")]
    public class TextTable : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public string key;
            public string english;
        }

        [SerializeField] private List<Entry> entries = new();

        public string Get(string key)
        {
            foreach (Entry entry in entries)
                if (entry.key == key) return entry.english;

            Debug.LogWarning("Text key not found: " + key, this);
            return key;
        }
    }
}
