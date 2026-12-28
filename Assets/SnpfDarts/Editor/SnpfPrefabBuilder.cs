using System.Collections.Generic;
using TMPro;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

namespace SnpfDartsEditor
{
    // Builds the prefab variants (1v1, 4P, 8P darts game and the stand-alone spectator board) from generated art + UdonSharp scripts. Safe to re-run.
    public static class SnpfPrefabBuilder
    {
        public const string PrefabDir = "Assets/SnpfDarts/Prefabs/";
        public const string SpectatorPrefabName = "SnpfDarts_SpectatorBoard";

        // What the SDK's Super-sampled UI Auto Fix assigns; baked in so scenes need no overrides.
        private const string SuperSampledUiMaterialPath = "Packages/com.vrchat.worlds/Editor/VRCSDK/SDK3/VRCSuperSampledUIMaterial.mat";

        private class Variant
        {
            public string Name;
            public int MaxPlayers;
            public bool Spectator;
            public Variant(string name, int maxPlayers) { Name = name; MaxPlayers = maxPlayers; }
            public static Variant SpectatorBoard(string name)
            {
                Variant v = new Variant(name, 0);
                v.Spectator = true;
                return v;
            }
        }

        private class DartParts
        {
            public GameObject MeshRoot;
            public MeshFilter BarrelFilter;
            public MeshFilter AccentFilter;
            public MeshFilter FlightFilter;
            public Renderer Barrel;
            public Renderer Shaft;
            public Renderer Flight;
            public Renderer Accent;
        }

        private const float CanvasW = 1000f;
        private const float CanvasH = 600f;
        private const float CanvasScale = 0.0009f;

        // Max glyph squeeze (%) for player names: TMP narrows the text this much before it shrinks the font.
        private const float NameSqueeze = 30f;
        private const float ColumnSqueeze = 40f;

        private static readonly Color UiBg = new Color(0.06f, 0.07f, 0.09f, 0.97f);
        private static readonly Color UiButton = new Color(0.16f, 0.19f, 0.25f, 1f);
        private static readonly Color UiAccent = new Color(0.16f, 0.45f, 0.85f, 1f);
        private static readonly Color UiFrame = new Color(1f, 0.84f, 0.29f, 1f);
        private static readonly Color UiMuted = new Color(0.62f, 0.66f, 0.72f, 1f);

        private static List<UdonSharpBehaviour> proxies;
        private static Sprite uiSprite;
        private static Material uiMaterial;
        private static TMP_FontAsset fReg;
        private static TMP_FontAsset fBlk;
        private static TMP_FontAsset fRegX;
        private static TMP_FontAsset fBlkX;

        private static bool building;
        private static Variant[] queue;
        private static int queueIndex;
        private static Scene previousScene;
        private static Scene buildScene;
        private static GameObject buildRoot;
        private static bool buildFailed;

        [MenuItem("Snpf Darts/3. Build Prefabs")]
        public static void BuildAll()
        {
            if (building)
            {
                EditorUtility.DisplayDialog("Snpf Darts", "A prefab build is already running.", "OK");
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Snpf Darts", "Leave Play mode before building prefabs.", "OK");
                return;
            }
            string missing;
            if (!SnpfUdonSharpAssetUtil.AllProgramAssetsExist(out missing))
            {
                EditorUtility.DisplayDialog("Snpf Darts", "Run '1. Create U# Program Assets and Compile' first. Missing program assets: " + missing, "OK");
                return;
            }
            if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
            {
                EditorUtility.DisplayDialog("Snpf Darts", "There are UdonSharp compile errors. Fix them (see the Console) and run step 1 again.", "OK");
                return;
            }
            if (TMP_Settings.instance == null)
            {
                EditorUtility.DisplayDialog("Snpf Darts", "TextMesh Pro Essentials are missing. Use Window > TextMeshPro > Import TMP Essential Resources, then retry.", "OK");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<Mesh>(SnpfArtFactory.ModelDir + "SnpfBoardDisc.asset") == null)
            {
                EditorUtility.DisplayDialog("Snpf Darts", "Run '2. Generate Art Assets' first.", "OK");
                return;
            }
            if (!SnpfFontFactory.AllExist())
            {
                EditorUtility.DisplayDialog("Snpf Darts", "The Eurostar font assets are missing. Run '2. Generate Art Assets' first (it creates them from Assets/SnpfDarts/Fonts).", "OK");
                return;
            }
            fReg = SnpfFontFactory.Load(SnpfFontFactory.Regular);
            fBlk = SnpfFontFactory.Load(SnpfFontFactory.Black);
            fRegX = SnpfFontFactory.Load(SnpfFontFactory.RegularExtended);
            fBlkX = SnpfFontFactory.Load(SnpfFontFactory.BlackExtended);
            uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            uiMaterial = AssetDatabase.LoadAssetAtPath<Material>(SuperSampledUiMaterialPath);
            if (uiMaterial == null) Debug.LogWarning("[SnpfDarts] VRChat's super-sampled UI material was not found; UI images keep Unity's default material.");
            System.IO.Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();
            queue = new Variant[] { new Variant("SnpfDarts_1v1", 2), new Variant("SnpfDarts_4P", 4), new Variant("SnpfDarts_8P", 8), Variant.SpectatorBoard(SpectatorPrefabName) };
            queueIndex = 0;
            building = true;
            try
            {
                StartVariant();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EndBuild(false);
            }
        }

        // One variant per editor tick: UdonSharp touches every new component from EditorApplication.delayCall callbacks,
        // so the scene objects must stay alive until those have run (destroying them early logs MissingReferenceException).
        private static void StartVariant()
        {
            Variant v = queue[queueIndex];
            EditorUtility.DisplayProgressBar("Snpf Darts", "Building " + v.Name, (float)queueIndex / queue.Length);
            previousScene = SceneManager.GetActiveScene();
            buildScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(buildScene);
            buildFailed = false;
            buildRoot = null;
            try
            {
                proxies = new List<UdonSharpBehaviour>();
                buildRoot = BuildRoot(v);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                buildFailed = true;
            }
            EditorApplication.delayCall += WaitOneTick;
        }

        private static void WaitOneTick()
        {
            EditorApplication.delayCall += FinishVariant;
        }

        private static void FinishVariant()
        {
            try
            {
                Variant v = queue[queueIndex];
                bool ok = !buildFailed;
                if (ok)
                {
                    try
                    {
                        foreach (UdonSharpBehaviour p in proxies) UdonSharpEditorUtility.CopyProxyToUdon(p);
                        PrefabUtility.SaveAsPrefabAsset(buildRoot, PrefabDir + v.Name + ".prefab");
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogException(e);
                        ok = false;
                    }
                }
                if (buildRoot != null) Object.DestroyImmediate(buildRoot);
                if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
                EditorSceneManager.CloseScene(buildScene, true);
                if (!ok)
                {
                    EndBuild(false);
                    return;
                }
                queueIndex++;
                if (queueIndex < queue.Length) StartVariant();
                else EndBuild(true);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                if (building) EndBuild(false);
            }
        }

        private static void EndBuild(bool success)
        {
            building = false;
            EditorUtility.ClearProgressBar();
            queue = null;
            proxies = null;
            buildRoot = null;
            if (!success)
            {
                Debug.LogError("[SnpfDarts] Prefab build aborted, see the errors above.");
                return;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int issues = SnpfPrefabValidator.ValidateAll();
            Debug.Log("[SnpfDarts] Prefabs built in " + PrefabDir + ". Validation: " + (issues == 0 ? "no issues." : issues + " issue(s), see the warnings above."));
        }

        // ---------------------------------------------------------------- generic helpers

        private static T AddU<T>(GameObject go, Networking.SyncType sync) where T : UdonSharpBehaviour
        {
            T t = UdonSharpUndo.AddComponent<T>(go);
            UdonBehaviour ub = UdonSharpEditorUtility.GetBackingUdonBehaviour(t);
            ub.SyncMethod = sync;
            proxies.Add(t);
            return t;
        }

        private static GameObject Child(Transform parent, string name, Vector3 pos)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            return g;
        }

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, string matName)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            if (matName != null) g.GetComponent<MeshRenderer>().sharedMaterial = SnpfArtFactory.GetMat(matName);
            return g;
        }

        private static GameObject MeshObj(string name, Transform parent, Mesh mesh, string matName, Vector3 pos)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = SnpfArtFactory.GetMat(matName);
            return g;
        }

        private static Mesh LoadMesh(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Mesh>(SnpfArtFactory.ModelDir + name + ".asset");
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++) SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
        }

        // ---------------------------------------------------------------- dart model

        private static DartParts BuildDartMesh(Transform parent)
        {
            DartParts d = new DartParts();
            GameObject root = Child(parent, "Mesh", Vector3.zero);
            d.MeshRoot = root;
            MeshObj("Tip", root.transform, LoadMesh("SnpfDartTip"), "SnpfTip", Vector3.zero);
            GameObject barrel = MeshObj("Barrel", root.transform, LoadMesh("SnpfDartBarrel3"), "SnpfBarrel3", Vector3.zero);
            GameObject accent = MeshObj("Accent", root.transform, LoadMesh("SnpfDartAccent3"), "SnpfAccent", Vector3.zero);
            GameObject shaft = MeshObj("Shaft", root.transform, LoadMesh("SnpfDartShaft"), "SnpfShaft", Vector3.zero);
            GameObject flight = MeshObj("Flight", root.transform, LoadMesh("SnpfDartFlight0"), "SnpfFlight", Vector3.zero);
            d.BarrelFilter = barrel.GetComponent<MeshFilter>();
            d.AccentFilter = accent.GetComponent<MeshFilter>();
            d.FlightFilter = flight.GetComponent<MeshFilter>();
            d.Barrel = barrel.GetComponent<MeshRenderer>();
            d.Accent = accent.GetComponent<MeshRenderer>();
            d.Shaft = shaft.GetComponent<MeshRenderer>();
            d.Flight = flight.GetComponent<MeshRenderer>();
            return d;
        }

        private static void WireVisual(SnpfDartVisual visual, DartParts parts, SnpfDartLoadout loadout)
        {
            visual.loadout = loadout;
            visual.flightFilter = parts.FlightFilter;
            visual.barrelFilter = parts.BarrelFilter;
            visual.accentFilter = parts.AccentFilter;
            visual.barrelRenderer = parts.Barrel;
            visual.shaftRenderer = parts.Shaft;
            visual.flightRenderer = parts.Flight;
            visual.accentRenderer = parts.Accent;
        }

        // ---------------------------------------------------------------- UI helpers

        private static RectTransform Place(GameObject go, float x, float y, float w, float h)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static GameObject UiObj(string name, Transform parent)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            g.layer = 0;
            return g;
        }

        private static Image MakeImage(Transform parent, string name, float x, float y, float w, float h, Color color, bool sliced)
        {
            GameObject g = UiObj(name, parent);
            Place(g, x, y, w, h);
            Image img = g.AddComponent<Image>();
            if (sliced)
            {
                img.sprite = uiSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            img.raycastTarget = false;
            ApplyUiMaterial(img);
            return img;
        }

        private static void ApplyUiMaterial(Image img)
        {
            if (uiMaterial != null) img.material = uiMaterial;
        }

        private static Color Rgb(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }

        // Centre-pivot placement (canvas pixels, y down) for rotated captions.
        private static void PlaceCentered(GameObject go, float cx, float cy, float w, float h, float rotZ)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        }

        // autoMin > 0 shrinks down to autoMin; squeeze narrows glyphs by up to that % first; spacing is 1/100 em.
        private static TextMeshProUGUI MakeText(Transform parent, string name, string text, float x, float y, float w, float h, float size, TextAlignmentOptions align, Color color, TMP_FontAsset font, bool wrap = false, float autoMin = 0f, float spacing = 0f, float squeeze = 0f)
        {
            GameObject g = UiObj(name, parent);
            Place(g, x, y, w, h);
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.enableWordWrapping = wrap;
            t.richText = true;
            if (autoMin > 0f || squeeze > 0f)
            {
                t.enableAutoSizing = true;
                t.fontSizeMin = autoMin > 0f ? autoMin : size;
                t.fontSizeMax = size;
                t.characterWidthAdjustment = squeeze;
            }
            if (spacing != 0f) t.characterSpacing = spacing;
            return t;
        }

        private static GameObject MakeButton(Transform parent, string name, string label, float x, float y, float w, float h, Color bg, float fontSize, SnpfDartsPanel panel, int id, bool withFrame, out GameObject frame)
        {
            frame = null;
            if (withFrame)
            {
                frame = UiObj(name + "_Frame", parent);
                Place(frame, x - 4f, y - 4f, w + 8f, h + 8f);
                Image fi = frame.AddComponent<Image>();
                fi.sprite = uiSprite;
                fi.type = Image.Type.Sliced;
                fi.color = UiFrame;
                fi.raycastTarget = false;
                ApplyUiMaterial(fi);
                frame.SetActive(false);
            }
            GameObject go = UiObj(name, parent);
            Place(go, x, y, w, h);
            Image img = go.AddComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            ApplyUiMaterial(img);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.selectedColor = Color.white;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            if (!string.IsNullOrEmpty(label))
            {
                TextMeshProUGUI t = MakeText(go.transform, "Label", label, 0f, 0f, w, h, fontSize, TextAlignmentOptions.Center, Color.white, fBlk, false, 10f);
                RectTransform lr = t.GetComponent<RectTransform>();
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = Vector2.zero;
                lr.offsetMax = Vector2.zero;
            }
            SnpfUiRelay relay = AddU<SnpfUiRelay>(go, Networking.SyncType.None);
            relay.panel = panel;
            relay.id = id;
            UdonBehaviour ub = UdonSharpEditorUtility.GetBackingUdonBehaviour(relay);
            UnityEventTools.AddStringPersistentListener(btn.onClick, ub.SendCustomEvent, "OnClick");
            return go;
        }

        private static TextMeshProUGUI ButtonLabel(GameObject button)
        {
            return button.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        }

        private static GameObject MakeCanvas(Transform parent, string name, Vector3 pos, float w, float h, bool interactive)
        {
            return MakeCanvas(parent, name, pos, w, h, interactive, CanvasScale);
        }

        private static GameObject MakeCanvas(Transform parent, string name, Vector3 pos, float w, float h, bool interactive, float scale)
        {
            GameObject c = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = new Vector3(scale, scale, scale);
            c.layer = 0;
            Canvas canvas = c.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rt = c.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            if (interactive)
            {
                c.AddComponent<VRCUiShape>();
                BoxCollider bc = c.AddComponent<BoxCollider>();
                bc.size = new Vector3(w, h, 1f);
                bc.center = Vector3.zero;
                bc.isTrigger = true;
            }
            return c;
        }

        // ---------------------------------------------------------------- root

        private static GameObject BuildRoot(Variant v)
        {
            if (v.Spectator) return BuildSpectatorRoot(v);
            GameObject root = new GameObject(v.Name);

            // ---- logic
            GameObject logic = Child(root.transform, "Logic", Vector3.zero);
            SnpfDartLoadout loadout = AddU<SnpfDartLoadout>(logic, Networking.SyncType.None);
            SnpfDartBallistics ballistics = AddU<SnpfDartBallistics>(logic, Networking.SyncType.None);
            GameObject gameGo = Child(root.transform, "Game", Vector3.zero);
            SnpfDartsGame game = AddU<SnpfDartsGame>(gameGo, Networking.SyncType.Manual);

            // ---- board
            GameObject boardGo = Child(root.transform, "Board", new Vector3(0f, 1.73f, 0f));
            SnpfDartBoard board = AddU<SnpfDartBoard>(boardGo, Networking.SyncType.None);
            MeshObj("Face", boardGo.transform, LoadMesh("SnpfBoardDisc"), "SnpfBoardFace", Vector3.zero);
            MeshObj("Surround", boardGo.transform, LoadMesh("SnpfBoardSurround"), "SnpfBoardSurround", new Vector3(0f, 0f, 0.001f));
            // Front cap at z 0.002 stays clear of the Face disc (z 0), so they never z-fight.
            GameObject body = Prim(PrimitiveType.Cylinder, "Body", boardGo.transform, new Vector3(0f, 0f, 0.0185f), new Vector3(0.451f, 0.0165f, 0.451f), "SnpfBoardSurround");
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Cube, "Backboard", boardGo.transform, new Vector3(0f, 0f, 0.05f), new Vector3(0.72f, 0.72f, 0.03f), "SnpfBackboard");
            BuildNumerals(boardGo.transform);

            GameObject aimFill = Prim(PrimitiveType.Quad, "AimFill", boardGo.transform, new Vector3(0f, 0f, -0.004f), new Vector3(0.06f, 0.11f, 1f), "SnpfAimFill");
            aimFill.SetActive(false);
            GameObject aimLineGo = Child(boardGo.transform, "AimLine", Vector3.zero);
            LineRenderer line = aimLineGo.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 4;
            line.startWidth = 0.004f;
            line.endWidth = 0.004f;
            line.alignment = LineAlignment.TransformZ;
            line.sharedMaterial = SnpfArtFactory.GetMat("SnpfAimLine");
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            aimLineGo.SetActive(false);

            SnpfDartShot[] shots = new SnpfDartShot[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject s = Child(boardGo.transform, "Shot" + i, Vector3.zero);
                SnpfDartShot shot = AddU<SnpfDartShot>(s, Networking.SyncType.None);
                SnpfDartVisual vis = AddU<SnpfDartVisual>(s, Networking.SyncType.None);
                DartParts parts = BuildDartMesh(s.transform);
                parts.MeshRoot.SetActive(false);
                WireVisual(vis, parts, loadout);
                shot.visual = vis;
                shot.meshRoot = parts.MeshRoot;
                shots[i] = shot;
            }
            board.boardTransform = boardGo.transform;
            board.aimFill = aimFill.transform;
            board.aimFillRenderer = aimFill.GetComponent<MeshRenderer>();
            board.aimLine = line;
            board.shots = shots;

            // ---- oche (foul line)
            GameObject oche = Child(root.transform, "OcheLine", new Vector3(0f, 0f, -2.37f));
            Prim(PrimitiveType.Cube, "Strip", oche.transform, new Vector3(0f, 0.003f, -0.025f), new Vector3(0.9f, 0.006f, 0.05f), "SnpfOche");

            // ---- pedestal with three hand darts
            GameObject pedGo = Child(root.transform, "Pedestal", new Vector3(0.95f, 0f, -2.55f));
            SnpfDartPedestal pedestal = AddU<SnpfDartPedestal>(pedGo, Networking.SyncType.None);
            Prim(PrimitiveType.Cylinder, "Base", pedGo.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.02f, 0.36f), "SnpfPedestal");
            Prim(PrimitiveType.Cylinder, "Column", pedGo.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.12f, 0.48f, 0.12f), "SnpfPedestal");
            Prim(PrimitiveType.Cube, "Tray", pedGo.transform, new Vector3(0f, 1.0f, 0.02f), new Vector3(0.34f, 0.03f, 0.26f), "SnpfPedestalTray");
            SnpfDartPickup[] darts = new SnpfDartPickup[3];
            float[] slotX = { -0.09f, 0f, 0.09f };
            for (int i = 0; i < 3; i++) darts[i] = BuildHandDart(pedGo.transform, i, slotX[i], loadout, game, board, ballistics);
            pedestal.darts = darts;

            // ---- power meter (desktop, local only)
            GameObject meterGo = Child(root.transform, "PowerMeter", new Vector3(0f, -5f, 0f));
            SnpfPowerMeter meter = AddU<SnpfPowerMeter>(meterGo, Networking.SyncType.None);
            GameObject meterVisual = Child(meterGo.transform, "Visual", Vector3.zero);
            Prim(PrimitiveType.Quad, "Bar", meterVisual.transform, Vector3.zero, new Vector3(0.4f, 0.028f, 1f), "SnpfMeterBar");
            Prim(PrimitiveType.Quad, "SweetSpot", meterVisual.transform, new Vector3(0f, 0f, -0.001f), new Vector3(0.05f, 0.028f, 1f), "SnpfMeterGood");
            GameObject marker = Prim(PrimitiveType.Quad, "Marker", meterVisual.transform, new Vector3(0f, 0f, -0.002f), new Vector3(0.008f, 0.05f, 1f), "SnpfMeterMarker");
            meter.visualRoot = meterVisual;
            meter.marker = marker.transform;
            meter.barWidth = 0.4f;
            foreach (SnpfDartPickup d in darts) d.meter = meter;

            // ---- panel and scoreboard
            SnpfDartsPanel panel;
            BuildPanel(root.transform, loadout, ballistics, out panel);
            SnpfDartsScoreboard scoreboard = BuildScoreboard(root.transform, v.MaxPlayers, game);

            // ---- catalog + references
            FillCatalog(loadout);
            loadout.game = game;
            ballistics.loadout = loadout;
            ballistics.board = board;
            game.board = board;
            game.loadout = loadout;
            game.ballistics = ballistics;
            game.pedestal = pedestal;
            game.panel = panel;
            game.scoreboard = scoreboard;
            game.ocheLine = oche.transform;
            game.maxPlayers = v.MaxPlayers;
            panel.game = game;
            scoreboard.game = game;
            return root;
        }

        private static void FillCatalog(SnpfDartLoadout l)
        {
            int nb = SnpfDartCatalog.BarrelNames.Length;
            l.barrelNames = (string[])SnpfDartCatalog.BarrelNames.Clone();
            l.barrelMassG = (float[])SnpfDartCatalog.BarrelMassG.Clone();
            l.barrelDiameterMm = new float[nb];
            l.barrelMaterials = new Material[nb];
            l.barrelMeshes = new Mesh[nb];
            l.accentMeshes = new Mesh[nb];
            for (int i = 0; i < nb; i++)
            {
                l.barrelDiameterMm[i] = SnpfDartCatalog.BarrelDiameterMm(i);
                l.barrelMaterials[i] = SnpfArtFactory.GetMat("SnpfBarrel" + i);
                l.barrelMeshes[i] = LoadMesh("SnpfDartBarrel" + i);
                l.accentMeshes[i] = LoadMesh("SnpfDartAccent" + i);
            }
            int ns = SnpfDartCatalog.ShapeNames.Length;
            l.shapeNames = (string[])SnpfDartCatalog.ShapeNames.Clone();
            l.shapeArea = (float[])SnpfDartCatalog.ShapeArea.Clone();
            l.shapeStability = (float[])SnpfDartCatalog.ShapeStability.Clone();
            l.shapeDrag = (float[])SnpfDartCatalog.ShapeDrag.Clone();
            l.flightMeshes = new Mesh[ns];
            for (int i = 0; i < ns; i++) l.flightMeshes[i] = LoadMesh("SnpfDartFlight" + i);
            l.fmatNames = (string[])SnpfDartCatalog.FMatNames.Clone();
            l.fmatStability = (float[])SnpfDartCatalog.FMatStability.Clone();
            l.fmatDrag = (float[])SnpfDartCatalog.FMatDrag.Clone();
            l.fmatThickness = (float[])SnpfDartCatalog.FMatThickness.Clone();
            l.fmatFlutter = (float[])SnpfDartCatalog.FMatFlutter.Clone();
            l.fmatGloss = (float[])SnpfDartCatalog.FMatGloss.Clone();
            l.swatches = SnpfDartCatalog.Swatches();
        }

        private static void BuildNumerals(Transform board)
        {
            int[] order = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
            GameObject holder = Child(board, "Numerals", Vector3.zero);
            for (int i = 0; i < 20; i++)
            {
                float ang = i * 18f;
                float rad = ang * Mathf.Deg2Rad;
                GameObject g = new GameObject("N" + order[i]);
                g.transform.SetParent(holder.transform, false);
                // TextMeshPro swaps the Transform for a RectTransform on creation, so the pose is applied afterwards.
                TextMeshPro t = g.AddComponent<TextMeshPro>();
                g.transform.localPosition = new Vector3(Mathf.Sin(rad) * 0.198f, Mathf.Cos(rad) * 0.198f, -0.001f);
                g.transform.localRotation = Quaternion.Euler(0f, 0f, -ang);
                g.transform.localScale = new Vector3(0.0075f, 0.0075f, 0.0075f);
                t.font = fBlk;
                t.text = order[i].ToString();
                t.fontSize = 36f;
                t.alignment = TextAlignmentOptions.Center;
                t.color = Color.white;
                t.enableWordWrapping = false;
                t.rectTransform.sizeDelta = new Vector2(10f, 5f);
            }
        }

        private static SnpfDartPickup BuildHandDart(Transform pedestal, int slot, float x, SnpfDartLoadout loadout, SnpfDartsGame game, SnpfDartBoard board, SnpfDartBallistics ballistics)
        {
            GameObject g = Child(pedestal, "Dart" + slot, new Vector3(x, 1.03f, 0.1f));
            Rigidbody rb = g.AddComponent<Rigidbody>();
            rb.mass = 0.03f;
            rb.useGravity = false;
            rb.isKinematic = true;
            CapsuleCollider cc = g.AddComponent<CapsuleCollider>();
            cc.direction = 2;
            cc.radius = 0.014f;
            cc.height = 0.15f;
            cc.center = new Vector3(0f, 0f, -0.07f);

            // VRChat 'Gun' grip: the ExactGun transform's +X axis follows the fingers (see VRChat's SimplePenSystem sample),
            // so +X is mapped onto the dart tip (+Z) and the transform sits on the barrel.
            GameObject exact = Child(g.transform, "ExactGun", new Vector3(0f, 0f, -0.055f));
            exact.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
            VRCPickup pickup = g.AddComponent<VRCPickup>();
            pickup.AutoHold = VRC_Pickup.AutoHoldMode.Yes;
            pickup.orientation = VRC_Pickup.PickupOrientation.Gun;
            pickup.ExactGun = exact.transform;
            pickup.UseText = "Lock / unlock aim";
            pickup.InteractionText = "Dart";
            pickup.proximity = 2f;
            pickup.DisallowTheft = true;
            pickup.ThrowVelocityBoostScale = 1f;
            SerializedObject pickupObject = new SerializedObject(pickup);
            SerializedProperty versionProp = pickupObject.FindProperty("version");
            if (versionProp != null)
            {
                versionProp.enumValueIndex = 1; // Version_1_1: modern auto-hold toggle
                pickupObject.ApplyModifiedPropertiesWithoutUndo();
            }
            VRCObjectSync objectSync = g.AddComponent<VRCObjectSync>();
            SnpfDartPickup dart = AddU<SnpfDartPickup>(g, Networking.SyncType.None);
            SnpfDartVisual vis = AddU<SnpfDartVisual>(g, Networking.SyncType.None);
            DartParts parts = BuildDartMesh(g.transform);
            WireVisual(vis, parts, loadout);
            dart.slot = slot;
            dart.game = game;
            dart.board = board;
            dart.ballistics = ballistics;
            dart.visual = vis;
            dart.pickup = pickup;
            dart.objectSync = objectSync;
            dart.meshRoot = parts.MeshRoot;
            dart.grabCollider = cc;
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            SetLayerRecursive(g, pickupLayer >= 0 ? pickupLayer : 0);
            return dart;
        }

        // ---------------------------------------------------------------- scoreboard

        private static SnpfDartsScoreboard BuildScoreboard(Transform root, int rows, SnpfDartsGame game)
        {
            float w = 900f;
            float h = 150f + rows * 52f;
            GameObject sb = Child(root, "Scoreboard", new Vector3(0.95f, 1.73f, 0.03f));
            SnpfDartsScoreboard board = AddU<SnpfDartsScoreboard>(sb, Networking.SyncType.None);
            Prim(PrimitiveType.Cube, "Backing", sb.transform, new Vector3(0f, 0f, 0.012f), new Vector3(w * CanvasScale + 0.04f, h * CanvasScale + 0.04f, 0.02f), "SnpfFrame");
            GameObject canvas = MakeCanvas(sb.transform, "Canvas", Vector3.zero, w, h, false);
            MakeImage(canvas.transform, "Background", 0f, 0f, w, h, UiBg, false);
            Color gold = new Color(1f, 0.84f, 0.29f, 1f);
            board.headerText = MakeText(canvas.transform, "Header", "", 24f, 10f, 852f, 56f, 34f, TextAlignmentOptions.Left, Color.white, fBlk, false, 18f, 0f, NameSqueeze);
            board.namesText = MakeText(canvas.transform, "Names", "", 24f, 76f, 480f, rows * 52f + 10f, 34f, TextAlignmentOptions.TopLeft, Color.white, fReg, false, 0f, 0f, ColumnSqueeze);
            board.scoresText = MakeText(canvas.transform, "Scores", "", 510f, 76f, 200f, rows * 52f + 10f, 34f, TextAlignmentOptions.TopRight, Color.white, fBlk);
            board.lastText = MakeText(canvas.transform, "Last", "", 720f, 76f, 160f, rows * 52f + 10f, 34f, TextAlignmentOptions.TopRight, UiMuted, fReg);
            board.bannerText = MakeText(canvas.transform, "Banner", "", 24f, h - 66f, 852f, 56f, 34f, TextAlignmentOptions.Left, gold, fBlk, false, 18f, 0f, NameSqueeze);
            board.game = game;
            return board;
        }

        // ---------------------------------------------------------------- spectator board

        private const float SpecW = 996f;
        private const float SpecH = 456f;
        private const float SpecScale = 0.0015f;

        // Mock-up in ./ref at 2x: 996 x 456 canvas px, y down. Keeps the demo text so it previews in the editor.
        private static GameObject BuildSpectatorRoot(Variant v)
        {
            GameObject root = new GameObject(v.Name);
            SnpfDartsSpectatorBoard spec = AddU<SnpfDartsSpectatorBoard>(root, Networking.SyncType.None);
            Prim(PrimitiveType.Cube, "Backing", root.transform, new Vector3(0f, 0f, 0.012f), new Vector3(SpecW * SpecScale + 0.03f, SpecH * SpecScale + 0.03f, 0.02f), "SnpfFrame");
            GameObject canvas = MakeCanvas(root.transform, "Canvas", Vector3.zero, SpecW, SpecH, false, SpecScale);
            Transform c = canvas.transform;

            Color grey = Rgb(153, 153, 153);
            MakeImage(c, "HeaderBar", 0f, 0f, SpecW, 68f, Color.black, false);
            MakeImage(c, "HeaderRule", 0f, 68f, SpecW, 2f, Rgb(23, 23, 23), false);
            MakeImage(c, "BodyBg", 0f, 70f, SpecW, 298f, Rgb(26, 26, 26), false);
            MakeImage(c, "FooterRule", 0f, 368f, SpecW, 2f, Rgb(13, 13, 13), false);
            MakeImage(c, "FooterBar", 0f, 370f, SpecW, 86f, Color.black, false);

            spec.turnText = MakeText(c, "TurnText", "TURN 7", 36f, 0f, 520f, 68f, 45f, TextAlignmentOptions.Left, grey, fRegX, false, 0f, 8f);
            spec.modeText = MakeText(c, "ModeText", "501", 466f, 0f, 500f, 68f, 45f, TextAlignmentOptions.Right, grey, fRegX, false, 0f, 8f);
            spec.nameText = MakeText(c, "NameText", "ImTheRealSlayer", 34f, 58f, 930f, 108f, 88f, TextAlignmentOptions.Left, Color.white, fBlkX, false, 28f, 0f, NameSqueeze);
            spec.scoreText = MakeText(c, "ScoreText", "298", 69f, 133f, 600f, 260f, 208f, TextAlignmentOptions.Center, Color.white, fBlkX, false, 70f);

            TextMeshProUGUI[] darts = new TextMeshProUGUI[3];
            string[] demoDarts = { "D10", "5", "-" };
            float[] dartCentreY = { 220f, 282f, 344f };
            for (int i = 0; i < 3; i++)
            {
                darts[i] = MakeText(c, "Dart" + i, demoDarts[i], 736f, dartCentreY[i] - 37f, 170f, 70f, 58f, TextAlignmentOptions.Center, Color.white, fReg);
            }
            spec.dartTexts = darts;

            // SCORE reads upwards on the left, THROW downwards on the right
            spec.scoreCaption = MakeText(c, "ScoreCaption", "SCORE", 0f, 0f, 300f, 50f, 36f, TextAlignmentOptions.Center, grey, fRegX);
            PlaceCentered(spec.scoreCaption.gameObject, 37f, 269f, 300f, 50f, 90f);
            TextMeshProUGUI throwCaption = MakeText(c, "ThrowCaption", "THROW", 0f, 0f, 300f, 50f, 36f, TextAlignmentOptions.Center, grey, fRegX);
            PlaceCentered(throwCaption.gameObject, 965f, 271f, 300f, 50f, -90f);

            spec.nextLabel = MakeText(c, "NextLabel", "UP NEXT:", 32f, 370f, 300f, 86f, 45f, TextAlignmentOptions.Left, grey, fRegX, false, 0f, 8f);
            spec.nextText = MakeText(c, "NextText", "JK Blazin'", 344f, 370f, 622f, 86f, 45f, TextAlignmentOptions.Left, grey, fBlkX, false, 20f, 0f, NameSqueeze);
            return root;
        }

        // ---------------------------------------------------------------- control panel

        private static void BuildPanel(Transform root, SnpfDartLoadout loadout, SnpfDartBallistics ballistics, out SnpfDartsPanel panelOut)
        {
            GameObject panelGo = Child(root, "ControlPanel", new Vector3(-1.15f, 1.2f, -2.5f));
            panelGo.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            SnpfDartsPanel panel = AddU<SnpfDartsPanel>(panelGo, Networking.SyncType.None);
            panelOut = panel;
            Prim(PrimitiveType.Cube, "Backplate", panelGo.transform, new Vector3(0f, 0f, 0.015f), new Vector3(CanvasW * CanvasScale + 0.05f, CanvasH * CanvasScale + 0.05f, 0.025f), "SnpfFrame");
            GameObject canvas = MakeCanvas(panelGo.transform, "Canvas", Vector3.zero, CanvasW, CanvasH, true);
            Transform c = canvas.transform;
            MakeImage(c, "Background", 0f, 0f, CanvasW, CanvasH, UiBg, false);
            panel.headerText = MakeText(c, "Header", "", 24f, 14f, 950f, 44f, 30f, TextAlignmentOptions.Left, Color.white, fBlk, false, 16f, 0f, NameSqueeze);
            panel.hintText = MakeText(c, "Hint", "", 24f, 546f, 952f, 50f, 20f, TextAlignmentOptions.Left, UiMuted, fReg, true);

            // tabs
            string[] tabNames = { "PLAY", "MY DARTS", "OPTIONS", "DEBUG" };
            float[] tabX = { 24f, 184f, 364f, 534f };
            float[] tabW = { 150f, 170f, 160f, 130f };
            GameObject[] tabFrames = new GameObject[4];
            GameObject[] tabButtons = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject fr;
                tabButtons[i] = MakeButton(c, "Tab" + i, tabNames[i], tabX[i], 64f, tabW[i], 46f, UiAccent, 26f, panel, i, true, out fr);
                tabFrames[i] = fr;
            }
            panel.tabFrames = tabFrames;
            panel.debugTabButton = tabButtons[3];

            GameObject[] pages = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                pages[i] = UiObj("Page" + i, c);
                Place(pages[i], 20f, 122f, 960f, 420f);
            }
            panel.tabPages = pages;
            BuildPlayPage(pages[0].transform, panel);
            BuildDartsPage(pages[1].transform, panel, loadout, ballistics, panelGo.transform);
            BuildOptionsPage(pages[2].transform, panel);
            panel.debugText = MakeText(pages[3].transform, "DebugText", "", 0f, 0f, 950f, 400f, 24f, TextAlignmentOptions.TopLeft, Color.white, fReg);
            panel.loadout = loadout;
            panel.ballistics = ballistics;
        }

        private static void BuildPlayPage(Transform page, SnpfDartsPanel panel)
        {
            GameObject[] modeFrames = new GameObject[3];
            string[] modeNames = { "301", "501", "Around the World" };
            for (int i = 0; i < 3; i++)
            {
                GameObject fr;
                MakeButton(page, "Mode" + i, modeNames[i], 0f, i * 86f, 260f, 76f, UiButton, 30f, panel, 10 + i, true, out fr);
                modeFrames[i] = fr;
            }
            panel.modeFrames = modeFrames;
            GameObject f;
            panel.joinButton = MakeButton(page, "Join", "JOIN GAME", 0f, 268f, 260f, 64f, new Color(0.15f, 0.55f, 0.30f, 1f), 28f, panel, 20, false, out f);
            panel.leaveButton = MakeButton(page, "Leave", "LEAVE GAME", 0f, 268f, 260f, 64f, new Color(0.60f, 0.22f, 0.22f, 1f), 28f, panel, 21, false, out f);
            panel.startButton = MakeButton(page, "Start", "START", 0f, 342f, 260f, 64f, UiAccent, 28f, panel, 22, false, out f);
            panel.endButton = MakeButton(page, "End", "END GAME", 0f, 342f, 260f, 64f, new Color(0.60f, 0.22f, 0.22f, 1f), 28f, panel, 23, false, out f);
            panel.skipButton = MakeButton(page, "Skip", "SKIP TURN", 280f, 342f, 200f, 64f, UiButton, 24f, panel, 24, false, out f);
            MakeText(page, "PlayersTitle", "Players", 290f, 0f, 300f, 36f, 26f, TextAlignmentOptions.Left, UiMuted, fRegX);
            panel.playersNames = MakeText(page, "PlayersNames", "", 290f, 40f, 420f, 290f, 30f, TextAlignmentOptions.TopLeft, Color.white, fReg, false, 0f, 0f, ColumnSqueeze);
            panel.playersScores = MakeText(page, "PlayersScores", "", 720f, 40f, 240f, 290f, 30f, TextAlignmentOptions.TopRight, Color.white, fBlk);
        }

        private static void BuildOptionsPage(Transform page, SnpfDartsPanel panel)
        {
            TextMeshProUGUI[] labels = new TextMeshProUGUI[4];
            string[] names = { "Double-in", "Double-out", "Foul line", "Keep aim lock" };
            for (int i = 0; i < 4; i++)
            {
                GameObject fr;
                GameObject b = MakeButton(page, "Option" + i, names[i], 0f, i * 90f, 420f, 76f, UiButton, 30f, panel, 30 + i, false, out fr);
                labels[i] = ButtonLabel(b);
            }
            panel.optionLabels = labels;
            MakeText(page, "OptionNotes",
                "Host-only options.\n\nDouble-in: first scoring dart must be a double (301/501).\nDouble-out: finish on a double; leaving 1 is a bust.\nFoul line: your feet must stay behind the line.\nKeep aim lock: the locked area stays for the whole turn.",
                450f, 0f, 500f, 360f, 24f, TextAlignmentOptions.TopLeft, UiMuted, fReg, true);
        }

        private static void BuildDartsPage(Transform page, SnpfDartsPanel panel, SnpfDartLoadout loadout, SnpfDartBallistics ballistics, Transform panelRoot)
        {
            MakeText(page, "PreviewTitle", "Preview", 0f, 0f, 230f, 30f, 22f, TextAlignmentOptions.Left, UiMuted, fRegX);
            panel.codeText = MakeText(page, "CodeText", "", 0f, 196f, 232f, 34f, 20f, TextAlignmentOptions.Left, Color.white, fBlk, false, 12f);

            GameObject inputGo = UiObj("CodeInput", page);
            Place(inputGo, 0f, 234f, 232f, 40f);
            Image inputBg = inputGo.AddComponent<Image>();
            inputBg.sprite = uiSprite;
            inputBg.type = Image.Type.Sliced;
            inputBg.color = new Color(0.12f, 0.14f, 0.18f, 1f);
            ApplyUiMaterial(inputBg);
            TMP_InputField input = inputGo.AddComponent<TMP_InputField>();
            input.targetGraphic = inputBg;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            input.navigation = nav;
            GameObject area = UiObj("Text Area", inputGo.transform);
            RectTransform ar = area.GetComponent<RectTransform>();
            ar.anchorMin = Vector2.zero;
            ar.anchorMax = Vector2.one;
            ar.offsetMin = new Vector2(8f, 4f);
            ar.offsetMax = new Vector2(-8f, -4f);
            area.AddComponent<RectMask2D>();
            TextMeshProUGUI txt = MakeText(area.transform, "Text", "", 0f, 0f, 200f, 30f, 22f, TextAlignmentOptions.Left, Color.white, fReg);
            TextMeshProUGUI ph = MakeText(area.transform, "Placeholder", "Enter a Dart Code", 0f, 0f, 200f, 30f, 20f, TextAlignmentOptions.Left, UiMuted, fReg);
            foreach (TextMeshProUGUI t in new TextMeshProUGUI[] { txt, ph })
            {
                RectTransform r = t.GetComponent<RectTransform>();
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
            }
            input.textViewport = ar;
            input.textComponent = txt;
            input.placeholder = ph;
            input.characterLimit = 12;
            panel.codeInput = input;
            GameObject fr0;
            MakeButton(page, "ApplyCode", "APPLY", 0f, 282f, 112f, 40f, UiAccent, 22f, panel, 70, false, out fr0);
            panel.codeStatusText = MakeText(page, "CodeStatus", "", 118f, 282f, 114f, 40f, 18f, TextAlignmentOptions.Left, UiMuted, fReg, false, 10f);

            // barrel / shape / flight material columns
            panel.barrelFrames = SelectorColumn(page, panel, "Barrel", 240f, 190f, SnpfDartCatalog.BarrelNames.Length, 40, delegate (int i)
            {
                return SnpfDartCatalog.BarrelNames[i] + "  " + SnpfDartCatalog.BarrelMassG[i] + " g";
            });
            panel.shapeFrames = SelectorColumn(page, panel, "Flight shape", 440f, 170f, SnpfDartCatalog.ShapeNames.Length, 50, delegate (int i)
            {
                return SnpfDartCatalog.ShapeNames[i];
            });
            panel.fmatFrames = SelectorColumn(page, panel, "Flight material", 620f, 170f, SnpfDartCatalog.FMatNames.Length, 60, delegate (int i)
            {
                return SnpfDartCatalog.FMatNames[i];
            });

            // colour swatches 8 x 4
            Color[] swatches = SnpfDartCatalog.Swatches();
            GameObject[] swatchFrames = new GameObject[swatches.Length];
            MakeText(page, "ColourTitle", "Colour (cosmetic)", 240f, 248f, 300f, 26f, 20f, TextAlignmentOptions.Left, UiMuted, fRegX);
            for (int i = 0; i < swatches.Length; i++)
            {
                GameObject fr;
                float sx = 240f + (i % 8) * 40f;
                float sy = 278f + (i / 8) * 36f;
                MakeButton(page, "Swatch" + i, "", sx, sy, 32f, 28f, swatches[i], 10f, panel, 100 + i, true, out fr);
                swatchFrames[i] = fr;
            }
            panel.swatchFrames = swatchFrames;

            // stat bars
            string[] statNames = { "Weight", "Speed", "Stability", "Grouping" };
            Transform[] bars = new Transform[4];
            TextMeshProUGUI[] values = new TextMeshProUGUI[4];
            panel.statText = MakeText(page, "StatText", "", 600f, 246f, 360f, 26f, 20f, TextAlignmentOptions.Left, Color.white, fReg, false, 12f);
            for (int i = 0; i < 4; i++)
            {
                float y = 282f + i * 34f;
                MakeText(page, "StatName" + i, statNames[i], 600f, y, 110f, 28f, 20f, TextAlignmentOptions.Left, UiMuted, fReg);
                MakeImage(page, "StatBg" + i, 712f, y + 4f, 190f, 18f, new Color(0.14f, 0.16f, 0.2f, 1f), true);
                Image fill = MakeImage(page, "StatFill" + i, 712f, y + 4f, 190f, 18f, UiAccent, true);
                bars[i] = fill.transform;
                values[i] = MakeText(page, "StatValue" + i, "", 906f, y, 54f, 28f, 20f, TextAlignmentOptions.Left, Color.white, fBlk, false, 12f);
            }
            panel.statBars = bars;
            panel.statValues = values;

            // 3D preview dart floating in front of the canvas, left of the MY DARTS page
            GameObject anchor = Child(panelRoot, "PreviewAnchor", new Vector3((135f - CanvasW * 0.5f) * CanvasScale, (CanvasH * 0.5f - 212f) * CanvasScale, -0.07f));
            anchor.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            SnpfDartVisual preview = AddU<SnpfDartVisual>(anchor, Networking.SyncType.None);
            DartParts parts = BuildDartMesh(anchor.transform);
            parts.MeshRoot.transform.localPosition = new Vector3(0f, 0f, 0.07f);
            parts.MeshRoot.SetActive(false);
            WireVisual(preview, parts, loadout);
            panel.previewVisual = preview;
            panel.previewRoot = anchor.transform;
            panel.previewMesh = parts.MeshRoot;
        }

        private delegate string LabelFor(int index);

        private static GameObject[] SelectorColumn(Transform page, SnpfDartsPanel panel, string title, float x, float w, int count, int idBase, LabelFor label)
        {
            MakeText(page, title + "Title", title, x, 0f, w + 60f, 28f, 20f, TextAlignmentOptions.Left, UiMuted, fRegX);
            GameObject[] frames = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                GameObject fr;
                MakeButton(page, title.Replace(" ", "") + i, label(i), x, 30f + i * 42f, w, 36f, UiButton, 18f, panel, idBase + i, true, out fr);
                frames[i] = fr;
            }
            return frames;
        }
    }
}
