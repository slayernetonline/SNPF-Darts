using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;

namespace SnpfDartsEditor
{
    // Creates a minimal VRChat test world (floor, wall, spawn, light) with the 4-player prefab so the game can be tried with ClientSim.
    public static class SnpfTestSceneBuilder
    {
        public const string SceneDir = "Assets/SnpfDarts/Scenes/";
        public const string ScenePath = SceneDir + "SnpfDartsTest.unity";

        [MenuItem("Snpf Darts/4. Create Test Scene")]
        public static void Create()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnpfPrefabBuilder.PrefabDir + "SnpfDarts_4P.prefab");
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("Snpf Darts", "Run '3. Build Prefabs' first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.05f, -4f);
            floor.transform.localScale = new Vector3(10f, 0.1f, 12f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = SnpfArtFactory.GetMat("SnpfFrame");

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "BackWall";
            wall.transform.position = new Vector3(0f, 2f, 0.2f);
            wall.transform.localScale = new Vector3(10f, 4f, 0.2f);
            wall.GetComponent<MeshRenderer>().sharedMaterial = SnpfArtFactory.GetMat("SnpfPedestalTray");

            GameObject spawn = new GameObject("Spawn");
            spawn.transform.position = new Vector3(0f, 0f, -5.5f);
            GameObject world = new GameObject("VRCWorld");
            VRCSceneDescriptor descriptor = world.AddComponent<VRCSceneDescriptor>();
            descriptor.spawns = new Transform[] { spawn.transform };

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = Vector3.zero;

            // Spectator board on the wall, linked to the game above.
            GameObject spectatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnpfPrefabBuilder.PrefabDir + SnpfPrefabBuilder.SpectatorPrefabName + ".prefab");
            if (spectatorPrefab != null)
            {
                GameObject spectator = (GameObject)PrefabUtility.InstantiatePrefab(spectatorPrefab);
                spectator.transform.position = new Vector3(-2.4f, 1.9f, 0.078f);
                int orphans;
                SnpfSpectatorLinker.LinkOpenScenes(out orphans);
            }

            Directory.CreateDirectory(SceneDir);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[SnpfDarts] Test scene saved to " + ScenePath + ". Press Play (ClientSim) to try it.");
        }
    }
}
