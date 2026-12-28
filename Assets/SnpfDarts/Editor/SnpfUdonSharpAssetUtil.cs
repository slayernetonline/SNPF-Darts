using System.IO;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace SnpfDartsEditor
{
    public static class SnpfUdonSharpAssetUtil
    {
        public const string ScriptsFolder = "Assets/SnpfDarts/Scripts";

        [MenuItem("Snpf Darts/1. Create U# Program Assets and Compile")]
        public static void CreateAndCompile()
        {
            int created = EnsureProgramAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UdonSharpProgramAsset.CompileAllCsPrograms(true);
            AssetDatabase.SaveAssets();
            Debug.Log("[SnpfDarts] U# program assets created: " + created + ". Compile requested - check the console for U# errors.");
        }

        public static int EnsureProgramAssets()
        {
            int created = 0;
            string[] guids = AssetDatabase.FindAssets("t:MonoScript", new[] { ScriptsFolder });
            foreach (string guid in guids)
            {
                string scriptPath = AssetDatabase.GUIDToAssetPath(guid);
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
                System.Type type = script != null ? script.GetClass() : null;
                if (type == null)
                {
                    Debug.LogWarning("[SnpfDarts] Script has no compiled class yet (compile errors?): " + scriptPath);
                    continue;
                }
                if (!typeof(UdonSharpBehaviour).IsAssignableFrom(type)) continue;
                if (UdonSharpEditorUtility.GetUdonSharpProgramAsset(type) != null) continue;

                string assetPath = Path.ChangeExtension(scriptPath, ".asset");
                UdonSharpProgramAsset programAsset = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
                programAsset.sourceCsScript = script;
                AssetDatabase.CreateAsset(programAsset, assetPath);
                created++;
            }
            return created;
        }

        public static bool AllProgramAssetsExist(out string missing)
        {
            missing = "";
            bool ok = true;
            string[] guids = AssetDatabase.FindAssets("t:MonoScript", new[] { ScriptsFolder });
            foreach (string guid in guids)
            {
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                System.Type type = script != null ? script.GetClass() : null;
                if (type == null || !typeof(UdonSharpBehaviour).IsAssignableFrom(type)) continue;
                if (UdonSharpEditorUtility.GetUdonSharpProgramAsset(type) == null)
                {
                    ok = false;
                    missing += type.Name + " ";
                }
            }
            return ok;
        }
    }
}
