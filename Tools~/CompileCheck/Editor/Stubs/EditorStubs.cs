// Hand-written stand-ins for the Unity Editor / UI / TMP / UdonSharp-editor APIs used by the Editor scripts (dev-only compile check).
// Signatures follow the real Unity 2022.3 / VRChat SDK 3.10.7 APIs as closely as known; they only prove internal consistency.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;

namespace UnityEngine
{
    public partial struct Vector2 { public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1); }
    public partial struct Matrix4x4 { }
    public static partial class Debug { public static void LogException(Exception e) { } }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum LineAlignment { View, TransformZ }
    public enum TextureFormat { RGBA32 }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public enum TextureWrapMode { Repeat, Clamp, Mirror }

    public partial class Object
    {
        public static void DestroyImmediate(Object o) { }
        public static T Instantiate<T>(T o) where T : Object => o;
    }
    public partial class Component
    {
        public T GetComponent<T>() where T : Component => default;
        public Component GetComponent(Type t) => null;
    }
    public partial class GameObject
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public int layer;
        public T AddComponent<T>() where T : Component => default;
        public T GetComponent<T>() where T : Component => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : Component => null;
        public static GameObject CreatePrimitive(PrimitiveType t) => null;
    }
    public partial class Transform
    {
        public Matrix4x4 localToWorldMatrix;
        public Vector3 lossyScale;
        public void SetParent(Transform p, bool worldPositionStays) { }
        public Transform Find(string n) => null;
    }
    public partial class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta, offsetMin, offsetMax;
    }
    public partial class Rigidbody : Component { public float mass; public bool useGravity; public bool isKinematic; }
    public partial class Collider { public bool isTrigger; }
    public partial class CapsuleCollider : Collider { public int direction; public float radius; public float height; public Vector3 center; }
    public partial class BoxCollider : Collider { public Vector3 size; public Vector3 center; }
    public partial class Renderer { public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows; }
    public partial class LineRenderer { public bool useWorldSpace; public bool loop; public float startWidth; public float endWidth; public LineAlignment alignment; }
    public partial class Mesh
    {
        public void SetVertices(List<Vector3> v) { }
        public void SetNormals(List<Vector3> v) { }
        public void SetUVs(int channel, List<Vector2> v) { }
        public void SetTriangles(List<int> t, int submesh) { }
        public void RecalculateBounds() { }
    }
    public partial class Shader { public static Shader Find(string name) => null; }
    public partial class Texture : Object { }
    public partial class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat f, bool mips) { }
        public void SetPixels32(Color32[] c) { }
        public byte[] EncodeToPNG() => null;
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
    }
    public partial class Font : Object { }
    public partial class Sprite : Object { }
    public partial class Material
    {
        public Material(Shader s) { }
        public Shader shader;
        public Texture mainTexture;
        public bool enableInstancing;
        public bool HasProperty(string n) => false;
    }
    public partial class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject => null; }
    public static partial class LayerMask { public static int NameToLayer(string n) => 0; }
    public partial class Light : Behaviour { public LightType type; public float intensity; public LightShadows shadows; }
    public static partial class RenderSettings { public static UnityEngine.Rendering.AmbientMode ambientMode; public static Color ambientLight; }
    public static partial class Gizmos
    {
        public static Color color;
        public static Matrix4x4 matrix;
        public static void DrawWireCube(Vector3 c, Vector3 s) { }
        public static void DrawLine(Vector3 a, Vector3 b) { }
    }
    public partial class Canvas : Behaviour { public RenderMode renderMode; }
}

namespace UnityEngine.TextCore.LowLevel
{
    public enum GlyphRenderMode { SMOOTH = 4118, SDF = 4165, SDFAA = 4166 }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum AmbientMode { Skybox, Trilight, Flat, Custom }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction<T0>(T0 arg0);
    public partial class UnityEventBase { }
    public partial class UnityEvent : UnityEventBase { }
}

namespace UnityEngine.SceneManagement
{
    public partial struct Scene
    {
        public bool IsValid() => true;
        public bool isLoaded => true;
        public GameObject[] GetRootGameObjects() => null;
    }
    public static partial class SceneManager
    {
        public static Scene GetActiveScene() => default;
        public static bool SetActiveScene(Scene s) => true;
        public static int sceneCount => 0;
        public static Scene GetSceneAt(int index) => default;
    }
}

namespace UnityEngine.UI
{
    public partial class Graphic { public Material material; }
    public partial class Image : MaskableGraphic
    {
        public Sprite sprite;
        public Type type;
        public enum Type { Simple, Sliced, Tiled, Filled }
    }
    public partial struct Navigation { public Mode mode; public enum Mode { None, Horizontal, Vertical, Automatic, Explicit } }
    public partial struct ColorBlock
    {
        public Color normalColor, highlightedColor, pressedColor, selectedColor, disabledColor;
        public float colorMultiplier, fadeDuration;
    }
    public partial class Selectable { public Navigation navigation; public ColorBlock colors; public Graphic targetGraphic; }
    public partial class Button : Selectable { public UnityEvent onClick = new UnityEvent(); }
    public partial class CanvasScaler : Behaviour { }
    public partial class GraphicRaycaster : Behaviour { }
    public partial class RectMask2D : Behaviour { }
}

namespace TMPro
{
    public enum TextAlignmentOptions { TopLeft, TopRight, Left, Center, Right }
    public enum FontStyles { Normal = 0, Bold = 1 }
    public enum AtlasPopulationMode { Static = 0, Dynamic = 1 }
    public partial class TMP_Character { }
    public partial class TMP_FontAsset : ScriptableObject
    {
        public static TMP_FontAsset CreateFontAsset(Font font, int samplingPointSize, int atlasPadding, UnityEngine.TextCore.LowLevel.GlyphRenderMode renderMode, int atlasWidth, int atlasHeight, AtlasPopulationMode atlasPopulationMode = AtlasPopulationMode.Dynamic, bool enableMultiAtlasSupport = true) => null;
        public bool TryAddCharacters(string characters, out string missingCharacters, bool includeFontFeatures = false) { missingCharacters = null; return true; }
        public Texture2D[] atlasTextures;
        public Material material;
        public AtlasPopulationMode atlasPopulationMode;
        public List<TMP_Character> characterTable;
        public void ReadFontAssetDefinition() { }
    }
    public partial class TMP_Text
    {
        public float fontSize;
        public TextAlignmentOptions alignment;
        public FontStyles fontStyle;
        public bool enableWordWrapping;
        public bool richText;
        public RectTransform rectTransform;
        public TMP_FontAsset font;
        public bool enableAutoSizing;
        public float fontSizeMin;
        public float fontSizeMax;
        public float characterSpacing;
        public float characterWidthAdjustment;
    }
    public partial class TMP_InputField
    {
        public Navigation navigation;
        public RectTransform textViewport;
        public TMP_Text textComponent;
        public Graphic placeholder;
        public int characterLimit;
    }
    public partial class TMP_Settings { public static TMP_Settings instance => null; }
}

namespace UnityEditor
{
    public static class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static bool isPlayingOrWillChangePlaymode;
    }
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItem : Attribute { public MenuItem(string path) { } }
    [Flags] public enum GizmoType { Pickable = 1, Selected = 2, Active = 4, NonSelected = 8 }
    [AttributeUsage(AttributeTargets.Method)] public sealed class DrawGizmo : Attribute { public DrawGizmo(GizmoType t) { } }
    public static class Handles
    {
        public static Color color;
        public static void DrawWireDisc(Vector3 center, Vector3 normal, float radius) { }
        public static void Label(Vector3 position, string text) { }
    }
    public static class EditorUtility
    {
        public static bool DisplayDialog(string title, string message, string ok) => true;
        public static void DisplayProgressBar(string title, string info, float progress) { }
        public static void ClearProgressBar() { }
        public static void CopySerialized(UnityEngine.Object source, UnityEngine.Object dest) { }
        public static void SetDirty(UnityEngine.Object o) { }
        public static void RevealInFinder(string path) { }
    }
    public enum ImportAssetOptions { Default = 0, ForceUpdate = 1 }
    [Flags] public enum ExportPackageOptions { Default = 0, Interactive = 1, Recurse = 2, IncludeDependencies = 4 }
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object => null;
        public static void CreateAsset(UnityEngine.Object o, string path) { }
        public static void AddObjectToAsset(UnityEngine.Object objectToAdd, UnityEngine.Object assetObject) { }
        public static bool DeleteAsset(string path) => true;
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static string[] FindAssets(string filter, string[] searchInFolders) => null;
        public static string GUIDToAssetPath(string guid) => null;
        public static void ImportAsset(string path, ImportAssetOptions options) { }
        public static T GetBuiltinExtraResource<T>(string path) where T : UnityEngine.Object => null;
        public static void ExportPackage(string[] assetPathNames, string fileName, ExportPackageOptions flags) { }
    }
    public enum TextureImporterType { Default }
    public enum TextureImporterCompression { CompressedHQ }
    public class AssetImporter : UnityEngine.Object
    {
        public static AssetImporter GetAtPath(string path) => null;
        public void SaveAndReimport() { }
    }
    public class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType;
        public bool mipmapEnabled;
        public int anisoLevel;
        public TextureWrapMode wrapMode;
        public int maxTextureSize;
        public TextureImporterCompression textureCompression;
    }
    public class MonoScript : UnityEngine.Object { public Type GetClass() => null; }
    public static class PrefabUtility
    {
        public static GameObject SaveAsPrefabAsset(GameObject root, string path) => null;
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object prefab) => null;
    }
    public class SerializedProperty
    {
        public int enumValueIndex;
        public SerializedPropertyType propertyType;
        public string propertyPath;
        public UnityEngine.Object objectReferenceValue;
        public bool NextVisible(bool enterChildren) => false;
    }
    public enum SerializedPropertyType { Generic = -1, Integer = 0, ObjectReference = 5 }
    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object o) { }
        public SerializedProperty FindProperty(string name) => null;
        public SerializedProperty GetIterator() => null;
        public bool ApplyModifiedPropertiesWithoutUndo() => true;
        public bool ApplyModifiedProperties() => true;
    }
}

namespace UnityEditor.Callbacks
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class PostProcessSceneAttribute : Attribute
    {
        public PostProcessSceneAttribute() { }
        public PostProcessSceneAttribute(int callbackOrder) { }
    }
}

namespace UnityEditor.Events
{
    public static class UnityEventTools
    {
        public static void AddStringPersistentListener(UnityEventBase unityEvent, UnityAction<string> call, string argument) { }
    }
}

namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public static class EditorSceneManager
    {
        public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => default;
        public static bool CloseScene(UnityEngine.SceneManagement.Scene scene, bool removeScene) => true;
        public static bool SaveScene(UnityEngine.SceneManagement.Scene scene, string path) => true;
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() => true;
        public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene scene) => true;
    }
}

namespace VRC.Udon
{
    public partial class UdonBehaviour : MonoBehaviour
    {
        public Networking.SyncType SyncMethod { get; set; }
        public void SendCustomEvent(string eventName) { }
    }
}

namespace VRC.SDKBase
{
    public static partial class Networking { public enum SyncType { None = 1, Continuous = 2, Manual = 3 } }
}

namespace VRC.SDK3.Components
{
    public partial class VRCUiShape : MonoBehaviour { }
    public partial class VRCSceneDescriptor : MonoBehaviour { public Transform[] spawns; }
}

namespace UdonSharp
{
    public partial class UdonSharpProgramAsset : ScriptableObject
    {
        public UnityEditor.MonoScript sourceCsScript;
        public static void CompileAllCsPrograms(bool forceCompile = false, bool editorBuild = true) { }
        public static bool AnyUdonSharpScriptHasError() => false;
    }
}

namespace UdonSharpEditor
{
    public static class UdonSharpUndo
    {
        public static T AddComponent<T>(GameObject gameObject) where T : UdonSharp.UdonSharpBehaviour => null;
    }
    public static class UdonSharpEditorUtility
    {
        public static UdonBehaviour GetBackingUdonBehaviour(UdonSharp.UdonSharpBehaviour behaviour) => null;
        public static void CopyProxyToUdon(UdonSharp.UdonSharpBehaviour proxy) { }
        public static UdonSharp.UdonSharpProgramAsset GetUdonSharpProgramAsset(Type type) => null;
    }
}
