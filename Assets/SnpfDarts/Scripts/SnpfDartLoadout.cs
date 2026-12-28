using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
#if VRC_ENABLE_PLAYER_PERSISTENCE
using VRC.SDK3.Persistence;
#endif

// Dart catalog + per-world persistence (PlayerData) + portable Dart Code. Catalog arrays are filled by the prefab builder.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartLoadout : UdonSharpBehaviour
{
    [Header("Catalog (filled by the prefab builder)")]
    public string[] barrelNames;
    public float[] barrelMassG;
    public float[] barrelDiameterMm;
    public Material[] barrelMaterials;
    public Mesh[] barrelMeshes;
    public Mesh[] accentMeshes;
    public string[] shapeNames;
    public float[] shapeArea;
    public float[] shapeStability;
    public float[] shapeDrag;
    public Mesh[] flightMeshes;
    public string[] fmatNames;
    public float[] fmatStability;
    public float[] fmatDrag;
    public float[] fmatThickness;
    public float[] fmatFlutter;
    public float[] fmatGloss;
    public Color[] swatches;

    [Header("Mass and drag model")]
    public float shaftMassG = 1.2f;
    public float flightMassG = 0.4f;
    public float barrelCd = 0.6f;
    public float flightCdA0 = 0.000055f;

    [Header("Links")]
    public SnpfDartsGame game;
    public string persistenceKey = "SnpfDarts_Loadout";

    [System.NonSerialized] public float sTotalG;
    [System.NonSerialized] public float sMassKg;
    [System.NonSerialized] public float sDiaMm;
    [System.NonSerialized] public float sCdA;
    [System.NonSerialized] public float sStability;
    [System.NonSerialized] public float sAreaEff;
    [System.NonSerialized] public float sFlutter;
    [System.NonSerialized] public int decodedPacked;

    private int localPacked = -1;
    private string codeAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private string hexDigits = "0123456789ABCDEF";

    public int PackLoadout(int barrel, int shape, int fmat, int rgb18)
    {
        return (1 << 28) | ((barrel & 7) << 25) | ((shape & 7) << 22) | ((fmat & 7) << 19) | (rgb18 & 0x3FFFF);
    }

    public bool IsValidPacked(int p)
    {
        if (p < 0 || ((p >> 28) & 3) != 1) return false;
        if (((p >> 25) & 7) >= barrelMassG.Length) return false;
        if (((p >> 22) & 7) >= shapeArea.Length) return false;
        if (((p >> 19) & 7) >= fmatStability.Length) return false;
        return true;
    }

    public int GetBarrel(int p) { return Mathf.Clamp((p >> 25) & 7, 0, barrelMassG.Length - 1); }
    public int GetShape(int p) { return Mathf.Clamp((p >> 22) & 7, 0, shapeArea.Length - 1); }
    public int GetFMat(int p) { return Mathf.Clamp((p >> 19) & 7, 0, fmatStability.Length - 1); }
    public int GetRgb18(int p) { return p & 0x3FFFF; }

    public Color Rgb18ToColor(int rgb)
    {
        return new Color(((rgb >> 12) & 63) / 63f, ((rgb >> 6) & 63) / 63f, (rgb & 63) / 63f, 1f);
    }

    public int ColorToRgb18(Color c)
    {
        int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 63f), 0, 63);
        int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 63f), 0, 63);
        int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 63f), 0, 63);
        return (r << 12) | (g << 6) | b;
    }

    public int DefaultLoadout()
    {
        Color c = new Color(0.85f, 0.12f, 0.15f, 1f);
        if (swatches != null && swatches.Length > 0) c = swatches[0];
        return PackLoadout(3, 0, 1, ColorToRgb18(c));
    }

    public string ColorHex(Color c)
    {
        return Hex2(Mathf.RoundToInt(c.r * 255f)) + Hex2(Mathf.RoundToInt(c.g * 255f)) + Hex2(Mathf.RoundToInt(c.b * 255f));
    }

    private string Hex2(int v)
    {
        v = Mathf.Clamp(v, 0, 255);
        return hexDigits.Substring(v >> 4, 1) + hexDigits.Substring(v & 15, 1);
    }

    public void ComputeStats(int p)
    {
        int b = GetBarrel(p);
        int s = GetShape(p);
        int m = GetFMat(p);
        float flightG = flightMassG * shapeArea[s] * fmatThickness[m];
        sTotalG = barrelMassG[b] + shaftMassG + flightG;
        sMassKg = sTotalG * 0.001f;
        sDiaMm = barrelDiameterMm[b];
        float r = sDiaMm * 0.0005f;
        sCdA = barrelCd * Mathf.PI * r * r + flightCdA0 * shapeDrag[s] * fmatDrag[m];
        sStability = Mathf.Max(0.2f, shapeStability[s] * fmatStability[m]);
        sAreaEff = shapeArea[s];
        sFlutter = fmatFlutter[m];
    }

    public int GetLocalLoadout()
    {
        if (localPacked < 0) localPacked = ReadPlayer(Networking.LocalPlayer);
        return localPacked;
    }

    public int GetPlayerLoadout(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player)) return DefaultLoadout();
        if (player.isLocal) return GetLocalLoadout();
        return ReadPlayer(player);
    }

    private int ReadPlayer(VRCPlayerApi player)
    {
#if VRC_ENABLE_PLAYER_PERSISTENCE
        if (Utilities.IsValid(player))
        {
            uint v;
            if (PlayerData.TryGetUInt(player, persistenceKey, out v) && v <= 1073741823u)
            {
                int packed = (int)v;
                if (IsValidPacked(packed)) return packed;
            }
        }
#endif
        return DefaultLoadout();
    }

    public void SetLocalLoadout(int packed)
    {
        localPacked = packed;
#if VRC_ENABLE_PLAYER_PERSISTENCE
        if (Utilities.IsValid(Networking.LocalPlayer)) PlayerData.SetUInt(persistenceKey, (uint)packed);
#endif
        if (game != null) game.OnLocalLoadoutChanged();
    }

#if VRC_ENABLE_PLAYER_PERSISTENCE
    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || !player.isLocal) return;
        localPacked = ReadPlayer(player);
        if (game != null) game.OnLocalLoadoutChanged();
    }
#endif

    private int CheckDigit(int packed)
    {
        int sum = 0;
        for (int i = 0; i < 6; i++) sum += ((packed >> (i * 5)) & 31) * (i + 3);
        return sum & 31;
    }

    public string EncodeCode(int packed)
    {
        string s = "";
        for (int i = 5; i >= 0; i--) s += codeAlphabet.Substring((packed >> (i * 5)) & 31, 1);
        s += codeAlphabet.Substring(CheckDigit(packed), 1);
        return s.Substring(0, 3) + "-" + s.Substring(3, 4);
    }

    public bool TryDecodeCode(string text)
    {
        if (text == null) return false;
        string t = text.ToUpper().Replace("-", "").Replace(" ", "").Replace("O", "0").Replace("I", "1").Replace("L", "1");
        if (t.Length != 7) return false;
        int val = 0;
        for (int i = 0; i < 6; i++)
        {
            int d = codeAlphabet.IndexOf(t.Substring(i, 1));
            if (d < 0) return false;
            val = (val << 5) | d;
        }
        int chk = codeAlphabet.IndexOf(t.Substring(6, 1));
        if (chk < 0 || chk != CheckDigit(val)) return false;
        if (!IsValidPacked(val)) return false;
        decodedPacked = val;
        return true;
    }
}
