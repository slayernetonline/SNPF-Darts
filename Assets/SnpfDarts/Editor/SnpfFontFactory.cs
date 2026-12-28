using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SnpfDartsEditor
{
    // Static ASCII SDF assets from the Eurostar TTFs; complete assets are kept so prefab references survive a re-run.
    public static class SnpfFontFactory
    {
        public const string FontDir = "Assets/SnpfDarts/Fonts/";

        public const string Regular = "EurostarRegular";
        public const string Black = "EurostarBlack";
        public const string RegularExtended = "EurostarRegularExtended";
        public const string BlackExtended = "EurostarBlackExtended";

        public static readonly string[] Names = { Regular, Black, RegularExtended, BlackExtended };

        private const int SamplingSize = 64;
        private const int Padding = 6;
        private const int AtlasSize = 1024;
        private const int MinCharacters = 90;

        public static string TtfPath(string name)
        {
            return FontDir + name + ".ttf";
        }

        public static string AssetPath(string name)
        {
            return FontDir + "Snpf" + name + "_SDF.asset";
        }

        public static TMP_FontAsset Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath(name));
        }

        public static bool AllExist()
        {
            foreach (string name in Names)
            {
                if (Load(name) == null) return false;
            }
            return true;
        }

        public static int GenerateAll()
        {
            int created = 0;
            foreach (string name in Names)
            {
                if (Generate(name)) created++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return created;
        }

        private static bool Generate(string name)
        {
            string assetPath = AssetPath(name);
            TMP_FontAsset existing = Load(name);
            if (existing != null && existing.characterTable != null && existing.characterTable.Count >= MinCharacters) return false;
            if (existing != null) AssetDatabase.DeleteAsset(assetPath);

            string ttfPath = TtfPath(name);
            AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceUpdate);
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogWarning("[SnpfDarts] Font file not found: " + ttfPath + ". Text using this font falls back to the TextMesh Pro default font.");
                return false;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font, SamplingSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, true);
            if (fontAsset == null)
            {
                Debug.LogWarning("[SnpfDarts] Could not create a font asset from " + ttfPath + " (is 'Include Font Data' enabled in the font import settings?).");
                return false;
            }

            StringBuilder ascii = new StringBuilder();
            for (int c = 32; c < 127; c++) ascii.Append((char)c);
            string missing;
            if (!fontAsset.TryAddCharacters(ascii.ToString(), out missing, true) && !string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning("[SnpfDarts] " + name + " is missing glyphs for: " + missing);
            }

            Texture2D[] atlases = fontAsset.atlasTextures;
            for (int i = 0; i < atlases.Length; i++) atlases[i].Apply(false, false);

            // The glyphs are baked now: switch to Static so builds never need the TTF.
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            string label = "Snpf" + name + "_SDF";
            for (int i = 0; i < atlases.Length; i++)
            {
                atlases[i].name = i == 0 ? label + " Atlas" : label + " Atlas " + i;
                AssetDatabase.AddObjectToAsset(atlases[i], fontAsset);
            }
            fontAsset.material.name = label + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            fontAsset.ReadFontAssetDefinition();
            EditorUtility.SetDirty(fontAsset);
            return true;
        }
    }
}
