using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace AntBridge.EditorTools
{
    /// <summary>
    /// Makes the TextMesh Pro fonts from the font files. They only hold the characters in the text table,
    /// so the large font files stay out of the finished game. Run it again after changing a text.
    /// </summary>
    public static class FontBuilder
    {
        private const string Fonts = "Assets/AntBridge/Art/Fonts/";
        private const string TextTablePath = "Assets/AntBridge/Data/TextTable.asset";
        private const int CharacterSize = 72;
        private const int Padding = 8;
        private const int AtlasSize = 1024;

        /// <summary>Each language in its own words, in the order of the Language enum.</summary>
        internal static readonly string[] LanguageNames = { "English", "繁體中文", "简体中文", "日本語" };

        [MenuItem("Ant Bridge/Update Fonts")]
        public static void UpdateFonts()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            var data = new SerializedObject(table);

            // English uses the Traditional Chinese font, which is the font of the design.
            TMP_FontAsset traditional = Build("RoundedTC", table, Language.TraditionalChinese, Language.English);
            data.FindProperty("englishFont").objectReferenceValue = traditional;
            data.FindProperty("traditionalChineseFont").objectReferenceValue = traditional;
            data.FindProperty("simplifiedChineseFont").objectReferenceValue = Build("RoundedSC", table, Language.SimplifiedChinese);
            data.FindProperty("japaneseFont").objectReferenceValue = Build("RoundedJP", table, Language.Japanese);
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ant Bridge] Fonts are up to date.");
        }

        internal static TMP_FontAsset Load(string name) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + name + " SDF.asset");

        private static TMP_FontAsset Build(string name, TextTable table, params Language[] languages)
        {
            var characters = new StringBuilder();
            for (char c = ' '; c <= '~'; c++) characters.Append(c);
            foreach (Language language in languages) characters.Append(table.AllText(language)).Append(LanguageNames[(int)language]);

            var file = AssetDatabase.LoadAssetAtPath<Font>(Fonts + name + ".ttf");
            TMP_FontAsset fresh = TMP_FontAsset.CreateFontAsset(file, CharacterSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            if (!fresh.TryAddCharacters(characters.ToString(), out string missing))
                Debug.LogError($"[Ant Bridge] {name} has no room or no drawing for: {missing}");
            fresh.atlasPopulationMode = AtlasPopulationMode.Static;
            fresh.name = name + " SDF";
            Texture2D atlas = fresh.atlasTexture;
            atlas.name = fresh.name + " Atlas";
            fresh.material.name = fresh.name + " Material";

            string path = Fonts + fresh.name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                AssetDatabase.AddObjectToAsset(atlas, fresh);
                AssetDatabase.AddObjectToAsset(fresh.material, fresh);
                return fresh;
            }

            // Fill the existing objects instead of replacing them, so labels in scenes keep their font.
            Material savedMaterial = saved.material;
            Texture2D savedAtlas = saved.atlasTexture;
            EditorUtility.CopySerialized(atlas, savedAtlas);
            EditorUtility.CopySerialized(fresh.material, savedMaterial);
            savedMaterial.SetTexture(ShaderUtilities.ID_MainTex, savedAtlas);
            EditorUtility.CopySerialized(fresh, saved);
            saved.material = savedMaterial;
            saved.atlasTextures = new[] { savedAtlas };
            saved.ReadFontAssetDefinition();
            EditorUtility.SetDirty(saved);
            return saved;
        }
    }
}
