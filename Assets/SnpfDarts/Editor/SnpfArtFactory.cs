using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SnpfDartsEditor
{
    // Generates every mesh, texture and material used by the prefabs (procedural placeholder art, safe to re-run).
    public static class SnpfArtFactory
    {
        public const string ModelDir = "Assets/SnpfDarts/Models/";
        public const string TexDir = "Assets/SnpfDarts/Textures/";
        public const string MatDir = "Assets/SnpfDarts/Materials/";

        public const string BoardTexPath = TexDir + "SnpfBoardFace.png";

        // Both shaders are on the VRChat mobile world whitelist, so the prefab stays Quest-compatible.
        public const string OpaqueShader = "VRChat/Mobile/Standard Lite";
        public const string TransparentShader = "UI/Default";

        [MenuItem("Snpf Darts/2. Generate Art Assets")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(ModelDir);
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
            try
            {
                EditorUtility.DisplayProgressBar("Snpf Darts", "Board texture", 0.05f);
                GenerateBoardTexture(2048);
                EditorUtility.DisplayProgressBar("Snpf Darts", "Meshes", 0.6f);
                GenerateMeshes();
                EditorUtility.DisplayProgressBar("Snpf Darts", "Materials", 0.9f);
                GenerateMaterials();
                EditorUtility.DisplayProgressBar("Snpf Darts", "Eurostar fonts", 0.95f);
                SnpfFontFactory.GenerateAll();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            Debug.Log("[SnpfDarts] Art assets generated in Assets/SnpfDarts (Models, Textures, Materials, Fonts).");
        }

        // ---------------------------------------------------------------- mesh helpers

        private class MeshBuilder
        {
            public List<Vector3> V = new List<Vector3>();
            public List<Vector3> N = new List<Vector3>();
            public List<Vector2> UV = new List<Vector2>();
            public List<int> T = new List<int>();

            public int Add(Vector3 p, Vector3 n, Vector2 uv)
            {
                V.Add(p);
                N.Add(n);
                UV.Add(uv);
                return V.Count - 1;
            }

            // Unity front faces are clockwise from the viewer: Cross(b-a, c-a) must point towards the viewer.
            public void Tri(int a, int b, int c, Vector3 facing)
            {
                Vector3 cross = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
                if (Vector3.Dot(cross, facing) >= 0f)
                {
                    T.Add(a); T.Add(b); T.Add(c);
                }
                else
                {
                    T.Add(a); T.Add(c); T.Add(b);
                }
            }

            public Mesh Build(string name)
            {
                Mesh m = new Mesh();
                m.name = name;
                m.SetVertices(V);
                m.SetNormals(N);
                m.SetUVs(0, UV);
                m.SetTriangles(T, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        // profile = (backward distance from the tip in mm, radius in mm) pairs; the dart points along +Z with its tip at the origin.
        private static void Lathe(MeshBuilder mb, float[] profile, int segments)
        {
            int count = profile.Length / 2;
            for (int s = 0; s < count - 1; s++)
            {
                float z0 = -profile[2 * s] * 0.001f;
                float r0 = profile[2 * s + 1] * 0.001f;
                float z1 = -profile[2 * s + 2] * 0.001f;
                float r1 = profile[2 * s + 3] * 0.001f;
                float dz = z1 - z0;
                float dr = r1 - r0;
                float len = Mathf.Sqrt(dz * dz + dr * dr);
                if (len < 1e-9f) continue;
                float nr = -dz / len;
                float nz = dr / len;
                int first = mb.V.Count;
                for (int j = 0; j <= segments; j++)
                {
                    float th = j * 2f * Mathf.PI / segments;
                    float c = Mathf.Cos(th);
                    float sn = Mathf.Sin(th);
                    Vector3 n = new Vector3(c * nr, sn * nr, nz);
                    mb.Add(new Vector3(c * r0, sn * r0, z0), n, new Vector2((float)j / segments, 0f));
                    mb.Add(new Vector3(c * r1, sn * r1, z1), n, new Vector2((float)j / segments, 1f));
                }
                for (int j = 0; j < segments; j++)
                {
                    int a = first + j * 2;
                    int b = a + 1;
                    int c2 = a + 2;
                    int d = a + 3;
                    Vector3 facing = mb.N[a];
                    mb.Tri(a, c2, b, facing);
                    mb.Tri(b, c2, d, facing);
                }
            }
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh Disc(float radius, int segments, float uvSpan)
        {
            MeshBuilder mb = new MeshBuilder();
            Vector3 normal = new Vector3(0f, 0f, -1f);
            int center = mb.Add(Vector3.zero, normal, new Vector2(0.5f, 0.5f));
            int ring = mb.V.Count;
            for (int i = 0; i < segments; i++)
            {
                float th = i * 2f * Mathf.PI / segments;
                Vector3 p = new Vector3(Mathf.Cos(th) * radius, Mathf.Sin(th) * radius, 0f);
                mb.Add(p, normal, new Vector2(0.5f + p.x / uvSpan, 0.5f + p.y / uvSpan));
            }
            for (int i = 0; i < segments; i++) mb.Tri(center, ring + i, ring + (i + 1) % segments, normal);
            return mb.Build("SnpfBoardDisc");
        }

        private static Mesh Annulus(float rInner, float rOuter, int segments)
        {
            MeshBuilder mb = new MeshBuilder();
            Vector3 normal = new Vector3(0f, 0f, -1f);
            for (int i = 0; i < segments; i++)
            {
                float th = i * 2f * Mathf.PI / segments;
                float c = Mathf.Cos(th);
                float s = Mathf.Sin(th);
                mb.Add(new Vector3(c * rInner, s * rInner, 0f), normal, new Vector2(0f, 0f));
                mb.Add(new Vector3(c * rOuter, s * rOuter, 0f), normal, new Vector2(1f, 1f));
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c2 = ((i + 1) % segments) * 2;
                int d = c2 + 1;
                mb.Tri(a, b, c2, normal);
                mb.Tri(b, d, c2, normal);
            }
            return mb.Build("SnpfBoardSurround");
        }

        private static Mesh BarrelMesh(float diaMm, string name)
        {
            float R = diaMm * 0.5f;
            float r0 = R * 0.96f;
            List<float> p = new List<float>();
            p.AddRange(new float[] { 32f, 1.3f, 32f, R * 0.62f, 35f, R * 0.93f, 38f, r0 });
            float[] ridges = { 42f, 46f, 50f, 54f, 58f, 62f, 66f };
            foreach (float zc in ridges) p.AddRange(new float[] { zc - 0.8f, r0, zc - 0.4f, R, zc + 0.4f, R, zc + 0.8f, r0 });
            p.AddRange(new float[] { 70f, r0, 75f, R * 0.82f, 79f, R * 0.62f, 79f, 0f });
            MeshBuilder mb = new MeshBuilder();
            Lathe(mb, p.ToArray(), 20);
            return mb.Build(name);
        }

        private static Mesh AccentMesh(float diaMm, string name)
        {
            float R = diaMm * 0.5f;
            float r0 = R * 0.96f;
            float rb = R * 1.012f;
            MeshBuilder mb = new MeshBuilder();
            Lathe(mb, new float[] { 38.4f, r0, 38.4f, rb, 40.4f, rb, 40.4f, r0 }, 20);
            Lathe(mb, new float[] { 68.0f, r0, 68.0f, rb, 70.0f, rb, 70.0f, r0 }, 20);
            return mb.Build(name);
        }

        private static Mesh TipMesh()
        {
            MeshBuilder mb = new MeshBuilder();
            Lathe(mb, new float[] { 0f, 0f, 4f, 0.55f, 12f, 0.85f, 32f, 1.3f }, 12);
            return mb.Build("SnpfDartTip");
        }

        private static Mesh ShaftMesh()
        {
            MeshBuilder mb = new MeshBuilder();
            Lathe(mb, new float[] { 79f, 0f, 79f, 3.2f, 85f, 3.2f, 85f, 2.4f, 114f, 2.1f, 114f, 0f }, 16);
            return mb.Build("SnpfDartShaft");
        }

        // Four double-sided vanes at 90 degrees. Flight front sits 109 mm behind the tip.
        private static Mesh FlightMesh(int shape)
        {
            float[] o = SnpfDartCatalog.ShapeOutline[shape];
            int pc = o.Length / 2;
            MeshBuilder mb = new MeshBuilder();
            for (int k = 0; k < 4; k++)
            {
                float th = k * Mathf.PI * 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(th), Mathf.Sin(th), 0f);
                Vector3 side = new Vector3(-Mathf.Sin(th), Mathf.Cos(th), 0f);
                for (int face = 0; face < 2; face++)
                {
                    Vector3 n = face == 0 ? side : -side;
                    int first = mb.V.Count;
                    for (int i = 0; i < pc; i++)
                    {
                        float a = o[2 * i];
                        float r = o[2 * i + 1];
                        Vector3 pos = dir * (r * 0.001f) + new Vector3(0f, 0f, -(109f + a) * 0.001f);
                        mb.Add(pos, n, new Vector2(a / 32f, r / 27f));
                    }
                    for (int i = 1; i < pc - 1; i++) mb.Tri(first, first + i, first + i + 1, n);
                }
            }
            return mb.Build("SnpfDartFlight" + shape);
        }

        private static void GenerateMeshes()
        {
            SaveMesh(Disc(0.2255f, 128, 0.451f), ModelDir + "SnpfBoardDisc.asset");
            SaveMesh(Annulus(0.2255f, 0.31f, 96), ModelDir + "SnpfBoardSurround.asset");
            SaveMesh(TipMesh(), ModelDir + "SnpfDartTip.asset");
            SaveMesh(ShaftMesh(), ModelDir + "SnpfDartShaft.asset");
            for (int i = 0; i < SnpfDartCatalog.BarrelNames.Length; i++)
            {
                float dia = SnpfDartCatalog.BarrelDiameterMm(i);
                SaveMesh(BarrelMesh(dia, "SnpfDartBarrel" + i), ModelDir + "SnpfDartBarrel" + i + ".asset");
                SaveMesh(AccentMesh(dia, "SnpfDartAccent" + i), ModelDir + "SnpfDartAccent" + i + ".asset");
            }
            for (int i = 0; i < SnpfDartCatalog.ShapeNames.Length; i++) SaveMesh(FlightMesh(i), ModelDir + "SnpfDartFlight" + i + ".asset");
        }

        // ---------------------------------------------------------------- board texture

        private static readonly Color BoardBlack = new Color(0.055f, 0.055f, 0.06f);
        private static readonly Color BoardCream = new Color(0.93f, 0.88f, 0.72f);
        private static readonly Color BoardRed = new Color(0.78f, 0.07f, 0.10f);
        private static readonly Color BoardGreen = new Color(0.04f, 0.48f, 0.24f);
        private static readonly Color BoardWire = new Color(0.82f, 0.82f, 0.80f);
        private static readonly Color BoardRim = new Color(0.035f, 0.035f, 0.04f);
        private static readonly float[] WireRadii = { 6.35f, 15.9f, 99.4f, 107.4f, 162f, 170f };

        // u,v in mm from the bull centre (v up). Matches the scoring geometry in SnpfDartBoard.
        private static Color BoardColor(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r > 170.65f) return BoardRim;
            for (int i = 0; i < WireRadii.Length; i++)
            {
                if (Mathf.Abs(r - WireRadii[i]) < 0.65f) return BoardWire;
            }
            if (r < 6.35f) return BoardRed;
            if (r < 15.9f) return BoardGreen;
            float ang = Mathf.Atan2(u, v) * Mathf.Rad2Deg;
            if (ang < 0f) ang += 360f;
            float sector = (ang + 9f) / 18f;
            int idx = ((int)Mathf.Floor(sector)) % 20;
            float frac = sector - Mathf.Floor(sector);
            if (Mathf.Min(frac, 1f - frac) * 0.314159f * r < 0.65f) return BoardWire;
            bool even = idx % 2 == 0;
            if (r > 162f || (r > 99.4f && r < 107.4f)) return even ? BoardRed : BoardGreen;
            return even ? BoardBlack : BoardCream;
        }

        private static void GenerateBoardTexture(int size)
        {
            Color32[] px = new Color32[size * size];
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    float r = 0f;
                    float g = 0f;
                    float b = 0f;
                    for (int sj = 0; sj < 2; sj++)
                    {
                        for (int si = 0; si < 2; si++)
                        {
                            float u = ((i + (si + 0.5f) * 0.5f) / size - 0.5f) * 451f;
                            float v = ((j + (sj + 0.5f) * 0.5f) / size - 0.5f) * 451f;
                            Color c = BoardColor(u, v);
                            r += c.r;
                            g += c.g;
                            b += c.b;
                        }
                    }
                    px[j * size + i] = new Color32((byte)Mathf.RoundToInt(r * 0.25f * 255f), (byte)Mathf.RoundToInt(g * 0.25f * 255f), (byte)Mathf.RoundToInt(b * 0.25f * 255f), 255);
                }
                if ((j & 255) == 0) EditorUtility.DisplayProgressBar("Snpf Darts", "Board texture", 0.05f + 0.5f * j / size);
            }
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            File.WriteAllBytes(BoardTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(BoardTexPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(BoardTexPath);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        // ---------------------------------------------------------------- materials

        public static Material GetMat(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(MatDir + name + ".mat");
        }

        private static Material Mat(string name, string shaderName, Color color, float metallic, float smooth, Texture tex)
        {
            string path = MatDir + name + ".mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.Exception("Shader not found: " + shaderName);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.color = color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (tex != null) m.mainTexture = tex;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void GenerateMaterials()
        {
            Texture2D boardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BoardTexPath);
            Mat("SnpfBoardFace", OpaqueShader, Color.white, 0f, 0.08f, boardTex);
            Mat("SnpfBoardSurround", OpaqueShader, new Color(0.05f, 0.05f, 0.055f), 0f, 0.25f, null);
            Mat("SnpfBackboard", OpaqueShader, new Color(0.16f, 0.12f, 0.09f), 0f, 0.2f, null);
            for (int i = 0; i < SnpfDartCatalog.BarrelNames.Length; i++)
                Mat("SnpfBarrel" + i, OpaqueShader, SnpfDartCatalog.BarrelColor[i], SnpfDartCatalog.BarrelMetallic[i], SnpfDartCatalog.BarrelSmooth[i], null);
            Mat("SnpfTip", OpaqueShader, new Color(0.78f, 0.78f, 0.80f), 1f, 0.8f, null);
            Mat("SnpfShaft", OpaqueShader, Color.white, 0.1f, 0.55f, null);
            Mat("SnpfFlight", OpaqueShader, Color.white, 0f, 0.8f, null);
            Mat("SnpfAccent", OpaqueShader, Color.white, 0.6f, 0.75f, null);
            Mat("SnpfPedestal", OpaqueShader, new Color(0.12f, 0.12f, 0.14f), 0.6f, 0.45f, null);
            Mat("SnpfPedestalTray", OpaqueShader, new Color(0.20f, 0.14f, 0.10f), 0f, 0.35f, null);
            Mat("SnpfFrame", OpaqueShader, new Color(0.06f, 0.065f, 0.08f), 0.2f, 0.4f, null);
            Mat("SnpfOche", OpaqueShader, new Color(0.95f, 0.95f, 0.92f), 0f, 0.3f, null);
            Mat("SnpfAimFill", TransparentShader, new Color(0.3f, 0.8f, 1f, 0.22f), 0f, 0f, null);
            Mat("SnpfAimLine", TransparentShader, Color.white, 0f, 0f, null);
            Mat("SnpfMeterBar", TransparentShader, new Color(0.05f, 0.05f, 0.07f, 0.85f), 0f, 0f, null);
            Mat("SnpfMeterGood", TransparentShader, new Color(0.2f, 0.9f, 0.35f, 0.9f), 0f, 0f, null);
            Mat("SnpfMeterMarker", TransparentShader, new Color(1f, 1f, 1f, 1f), 0f, 0f, null);
        }
    }
}
