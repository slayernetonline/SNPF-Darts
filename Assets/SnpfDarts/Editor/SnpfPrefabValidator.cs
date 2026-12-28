using System.Text;
using UdonSharp;
using UnityEditor;
using UnityEngine;

namespace SnpfDartsEditor
{
    // Sanity check for the generated prefabs: every serialized object reference must be filled and every renderer needs mesh + material.
    public static class SnpfPrefabValidator
    {
        [MenuItem("Snpf Darts/Validate Prefabs")]
        public static void ValidateMenu()
        {
            int issues = ValidateAll();
            if (issues == 0) EditorUtility.DisplayDialog("Snpf Darts", "All SnpfDarts prefabs passed validation.", "OK");
            else EditorUtility.DisplayDialog("Snpf Darts", issues + " issue(s) found. See the Console for details.", "OK");
        }

        public static int ValidateAll()
        {
            int issues = 0;
            string[] guids = AssetDatabase.FindAssets("SnpfDarts_ t:Prefab", new[] { "Assets/SnpfDarts/Prefabs" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) issues += ValidatePrefab(prefab, path);
            }
            return issues;
        }

        private static int ValidatePrefab(GameObject root, string path)
        {
            int issues = 0;
            foreach (UdonSharpBehaviour behaviour in root.GetComponentsInChildren<UdonSharpBehaviour>(true))
            {
                SerializedObject so = new SerializedObject(behaviour);
                SerializedProperty it = so.GetIterator();
                bool enter = true;
                while (it.NextVisible(enter))
                {
                    enter = true;
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.propertyPath == "m_Script") continue;
                    if (it.objectReferenceValue != null) continue;
                    // Spectator boards are linked to a game in the scene (SnpfSpectatorLinker), not inside the prefab.
                    if (behaviour is SnpfDartsSpectatorBoard && it.propertyPath == "game") continue;
                    issues++;
                    Debug.LogWarning("[SnpfDarts] " + path + ": " + PathOf(behaviour.transform) + " (" + behaviour.GetType().Name + ") field '" + it.propertyPath + "' is not assigned.");
                }
            }
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (r.sharedMaterial == null || f == null || f.sharedMesh == null)
                {
                    issues++;
                    Debug.LogWarning("[SnpfDarts] " + path + ": " + PathOf(r.transform) + " has no mesh or material.");
                }
            }
            return issues;
        }

        private static string PathOf(Transform t)
        {
            StringBuilder sb = new StringBuilder(t.name);
            while (t.parent != null)
            {
                t = t.parent;
                sb.Insert(0, t.name + "/");
            }
            return sb.ToString();
        }
    }
}
