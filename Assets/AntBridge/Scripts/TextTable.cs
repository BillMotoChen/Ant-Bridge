using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>All text shown to players, in every language, and the font of each language.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Text Table")]
    public class TextTable : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public string key;
            public string english;
            public string traditionalChinese;
            public string simplifiedChinese;
            public string japanese;

            public string In(Language language) => language switch
            {
                Language.TraditionalChinese => traditionalChinese,
                Language.SimplifiedChinese => simplifiedChinese,
                Language.Japanese => japanese,
                _ => english
            };
        }

        [Header("Fonts")]
        [SerializeField] private TMP_FontAsset englishFont;
        [SerializeField] private TMP_FontAsset traditionalChineseFont;
        [SerializeField] private TMP_FontAsset simplifiedChineseFont;
        [SerializeField] private TMP_FontAsset japaneseFont;

        [Tooltip("After changing a text, run the menu Ant Bridge > Update Fonts. The fonts only hold the characters used here.")]
        [SerializeField] private List<Entry> entries = new();

        public TMP_FontAsset FontFor(Language language) => language switch
        {
            Language.TraditionalChinese => traditionalChineseFont,
            Language.SimplifiedChinese => simplifiedChineseFont,
            Language.Japanese => japaneseFont,
            _ => englishFont
        };

        /// <summary>The text in the language on screen, or in English when the translation is still empty.</summary>
        public string Get(string key)
        {
            foreach (Entry entry in entries)
            {
                if (entry.key != key) continue;
                string text = entry.In(Localization.Current);
                return string.IsNullOrEmpty(text) ? entry.english : text;
            }

            Debug.LogWarning("Text key not found: " + key, this);
            return key;
        }

        /// <summary>Every text of one language in a row. Used to find out which characters a font needs.</summary>
        public string AllText(Language language)
        {
            var all = new System.Text.StringBuilder();
            foreach (Entry entry in entries) all.Append(entry.In(language)).Append(entry.english);
            return all.ToString();
        }
    }
}
