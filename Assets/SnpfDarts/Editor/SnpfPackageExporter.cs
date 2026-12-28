using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SnpfDartsEditor
{
    // Exports the finished prefabs plus everything they reference as a .unitypackage for import into other worlds.
    public static class SnpfPackageExporter
    {
        public const string OutputPath = "Exports/SnpfDarts_v1.unitypackage";

        [MenuItem("Snpf Darts/5. Export UnityPackage")]
        public static void Export()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SnpfPrefabBuilder.PrefabDir + "SnpfDarts_4P.prefab") == null)
            {
                EditorUtility.DisplayDialog("Snpf Darts", "Run '3. Build Prefabs' first.", "OK");
                return;
            }
            // The Editor folder (builder tools), the test scene and the generated SerializedUdonPrograms are deliberately left out:
            // UdonSharp regenerates its serialized programs when the package is imported into another project.
            string[] candidates =
            {
                "Assets/SnpfDarts/Prefabs",
                "Assets/SnpfDarts/Scripts",
                "Assets/SnpfDarts/Models",
                "Assets/SnpfDarts/Materials",
                "Assets/SnpfDarts/Textures",
                "Assets/SnpfDarts/README.txt"
            };
            List<string> paths = new List<string>();
            foreach (string c in candidates)
            {
                if (File.Exists(c) || Directory.Exists(c)) paths.Add(c);
            }
            // Only the SDF font assets ship; the Eurostar TTFs stay out (no licence info in the files).
            foreach (string fontName in SnpfFontFactory.Names)
            {
                string fontAsset = SnpfFontFactory.AssetPath(fontName);
                if (File.Exists(fontAsset)) paths.Add(fontAsset);
            }
            Directory.CreateDirectory("Exports");
            AssetDatabase.ExportPackage(paths.ToArray(), OutputPath, ExportPackageOptions.Recurse);
            Debug.Log("[SnpfDarts] Exported " + OutputPath + " (" + paths.Count + " roots). Import it into another VRChat world project that has UdonSharp and TextMesh Pro Essentials.");
            EditorUtility.RevealInFinder(OutputPath);
        }
    }
}
