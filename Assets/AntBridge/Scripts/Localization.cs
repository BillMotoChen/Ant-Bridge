using System;
using UnityEngine;

namespace AntBridge
{
    public enum Language
    {
        English,
        TraditionalChinese,
        SimplifiedChinese,
        Japanese
    }

    /// <summary>The language on screen. Labels listen to Changed, so a new language shows at once.</summary>
    public static class Localization
    {
        // Saved instead of the enum number, so the order of the enum may change later.
        private static readonly string[] Codes = { "en", "zh-Hant", "zh-Hans", "ja" };

        public static Language Current { get; private set; }
        public static event Action Changed;

        public static string ToCode(Language language) => Codes[(int)language];

        /// <summary>Uses the language of the phone when the player never chose one.</summary>
        public static void Use(string savedCode)
        {
            int index = Array.IndexOf(Codes, savedCode);
            Language language = index >= 0 ? (Language)index : DeviceLanguage();
            if (language == Current) return;
            Current = language;
            Changed?.Invoke();
        }

        private static Language DeviceLanguage() => Application.systemLanguage switch
        {
            SystemLanguage.ChineseTraditional => Language.TraditionalChinese,
            SystemLanguage.ChineseSimplified or SystemLanguage.Chinese => Language.SimplifiedChinese,
            SystemLanguage.Japanese => Language.Japanese,
            _ => Language.English
        };
    }
}
