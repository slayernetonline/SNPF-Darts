// Minimal hand-written stand-ins for the Unity APIs used by the runtime scripts (dev-only compile check).
using System;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)] public class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.All)] public class HideInInspectorAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class SerializeFieldAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.All)] public class SpaceAttribute : Attribute { public SpaceAttribute() { } public SpaceAttribute(float h) { } }

    public partial struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }

    public partial struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? new Vector3(x / m, y / m, z / m) : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
    }

    public partial struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => new Quaternion();
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) => new Quaternion();
        public static Quaternion LookRotation(Vector3 forward) => new Quaternion();
        public static Quaternion Euler(float x, float y, float z) => new Quaternion();
        public static Quaternion AngleAxis(float a, Vector3 axis) => new Quaternion();
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion();
        public static Vector3 operator *(Quaternion a, Vector3 v) => v;
    }

    public partial struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; this.a = 1; }
        public static Color red => new Color(1, 0, 0, 1);
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color operator *(Color a, float d) => new Color(a.r * d, a.g * d, a.b * d, a.a * d);
        public static void RGBToHSV(Color c, out float h, out float s, out float v) { h = 0; s = 0; v = 0; }
        public static Color HSVToRGB(float h, float s, float v) => new Color(h, s, v, 1);
    }

    public partial struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }

    public static partial class Mathf
    {
        public const float PI = 3.14159274f;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        public static float Abs(float f) => Math.Abs(f);
        public static int Abs(int f) => Math.Abs(f);
        public static float Sqrt(float f) => (float)Math.Sqrt(f);
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Pow(float f, float p) => (float)Math.Pow(f, p);
        public static float Exp(float f) => (float)Math.Exp(f);
        public static float Log(float f) => (float)Math.Log(f);
        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => v < 0 ? 0 : (v > 1 ? 1 : v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Round(float f) => (float)Math.Round(f);
        public static int RoundToInt(float f) => (int)Math.Round(f);
        public static float Floor(float f) => (float)Math.Floor(f);
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static float Sign(float f) => f >= 0 ? 1f : -1f;
        public static float Repeat(float t, float length) => t - (float)Math.Floor(t / length) * length;
        public static float PingPong(float t, float length) => 0;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }

    public static partial class Time { public static float time => 0; public static float deltaTime => 0.01f; public static float realtimeSinceStartup => 0; }
    public static partial class Random { public static float value => 0.5f; public static int Range(int a, int b) => a; public static float Range(float a, float b) => a; }
    public static partial class Debug { public static void Log(object m) { } public static void LogWarning(object m) { } public static void LogError(object m) { } }

    public partial class Object { public string name; }
    public partial class Component : Object { public GameObject gameObject; public Transform transform; }
    public partial class Behaviour : Component { public bool enabled; }
    public partial class MonoBehaviour : Behaviour { }

    public partial class Transform : Component
    {
        public Vector3 position, localPosition, localScale, forward, right, up;
        public Quaternion rotation, localRotation;
        public Transform parent;
        public int childCount;
        public Vector3 TransformPoint(Vector3 p) => p;
        public Vector3 InverseTransformPoint(Vector3 p) => p;
        public Vector3 TransformDirection(Vector3 d) => d;
        public Vector3 InverseTransformDirection(Vector3 d) => d;
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public void Rotate(Vector3 axis, float angle) { }
        public void SetParent(Transform p) { }
        public Transform GetChild(int i) => null;
    }

    public partial class GameObject : Object { public Transform transform; public bool activeSelf; public void SetActive(bool v) { } }
    public partial class Shader : Object { }
    public partial class Material : Object { public Color color; public void SetFloat(string n, float v) { } public void SetColor(string n, Color c) { } }
    public partial class Mesh : Object { }
    public partial class Renderer : Component { public Material material; public Material sharedMaterial; public bool enabled; }
    public partial class MeshRenderer : Renderer { }
    public partial class LineRenderer : Renderer { public Color startColor, endColor; public void SetPosition(int i, Vector3 p) { } public int positionCount; }
    public partial class MeshFilter : Component { public Mesh sharedMesh; }
    public partial class Collider : Component { public bool enabled; }
}

namespace UnityEngine.UI
{
    public partial class Graphic : UnityEngine.Behaviour { public UnityEngine.Color color; public bool raycastTarget; }
    public partial class MaskableGraphic : Graphic { }
    public partial class Selectable : UnityEngine.Behaviour { }
}

namespace TMPro
{
    public partial class TMP_Text : UnityEngine.UI.MaskableGraphic { public string text; }
    public partial class TextMeshProUGUI : TMP_Text { }
    public partial class TextMeshPro : TMP_Text { }
    public partial class TMP_InputField : UnityEngine.UI.Selectable { public string text; }
}
