using UdonSharp;
using UnityEngine;

// Board geometry (WDF), scoring, local aim-rectangle visuals and aim-lock state.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartBoard : UdonSharpBehaviour
{
    [Header("Links")]
    public Transform boardTransform;
    public Transform aimFill;
    public Renderer aimFillRenderer;
    public LineRenderer aimLine;
    public SnpfDartShot[] shots;

    [Header("Aim rectangle")]
    public Color aimFreeColor = new Color(0.3f, 0.8f, 1f, 1f);
    public Color aimLockedColor = new Color(0.2f, 1f, 0.35f, 1f);
    public float maxAimRadiusMm = 190f;
    public float aimOffsetZ = 0.004f;
    public float aimFillAlpha = 0.22f;

    [Header("Surround")]
    public float backboardHalfMm = 350f;

    [System.NonSerialized] public bool lockActive;
    [System.NonSerialized] public float lockU;
    [System.NonSerialized] public float lockV;
    [System.NonSerialized] public float lockHx;
    [System.NonSerialized] public float lockHy;

    private int[] sectorOrder = new int[] { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
    private Material fillMat;
    private bool rectShown;

    private void Start()
    {
        fillMat = aimFillRenderer.material;
        HideAimRect();
    }

    public Vector3 BoardToWorld(float uMm, float vMm)
    {
        return boardTransform.TransformPoint(new Vector3(uMm * 0.001f, vMm * 0.001f, 0f));
    }

    public Vector3 WorldToBoardM(Vector3 world)
    {
        return boardTransform.InverseTransformPoint(world);
    }

    public Vector3 WorldToBoardDirM(Vector3 dir)
    {
        return boardTransform.InverseTransformDirection(dir);
    }

    // code = segment * 4 + multiplier. segment 0 = miss, 25 = bull (outer bull x1, inner bull x2).
    public int ScoreAt(float uMm, float vMm)
    {
        float r = Mathf.Sqrt(uMm * uMm + vMm * vMm);
        if (r > 170f) return 0;
        if (r <= 6.35f) return 25 * 4 + 2;
        if (r <= 15.9f) return 25 * 4 + 1;
        float ang = Mathf.Atan2(uMm, vMm) * Mathf.Rad2Deg;
        if (ang < 0f) ang += 360f;
        int idx = ((int)Mathf.Floor((ang + 9f) / 18f)) % 20;
        int mult = 1;
        if (r > 99.4f && r <= 107.4f) mult = 3;
        else if (r > 162f) mult = 2;
        return sectorOrder[idx] * 4 + mult;
    }

    public int SegmentOf(int code) { return code >> 2; }
    public int MultOf(int code) { return code & 3; }
    public int PointsOf(int code) { return (code >> 2) * (code & 3); }

    public string Label(int code)
    {
        int seg = code >> 2;
        int mult = code & 3;
        if (mult == 0 || seg == 0) return "MISS";
        if (seg == 25) return mult == 2 ? "BULL" : "25";
        string prefix = "S";
        if (mult == 3) prefix = "T";
        else if (mult == 2) prefix = "D";
        return prefix + seg.ToString();
    }

    // Compact broadcast style: 5, D10, T20, 25, BULL, MISS.
    public string ShortLabel(int code)
    {
        int seg = code >> 2;
        int mult = code & 3;
        if (mult == 0 || seg == 0) return "MISS";
        if (seg == 25) return mult == 2 ? "BULL" : "25";
        if (mult == 3) return "T" + seg.ToString();
        if (mult == 2) return "D" + seg.ToString();
        return seg.ToString();
    }

    public bool SticksAt(float uMm, float vMm)
    {
        return Mathf.Abs(uMm) <= backboardHalfMm && Mathf.Abs(vMm) <= backboardHalfMm;
    }

    public int PackLand(float uMm, float vMm)
    {
        int iu = Mathf.Clamp(Mathf.RoundToInt(uMm * 10f), -16000, 16000) + 16384;
        int iv = Mathf.Clamp(Mathf.RoundToInt(vMm * 10f), -16000, 16000) + 16384;
        return (iu << 16) | iv;
    }

    public float LandU(int packed) { return (((packed >> 16) & 0xFFFF) - 16384) * 0.1f; }
    public float LandV(int packed) { return ((packed & 0xFFFF) - 16384) * 0.1f; }

    public void LockAim(float u, float v, float hx, float hy)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        if (r > maxAimRadiusMm)
        {
            float s = maxAimRadiusMm / r;
            u *= s;
            v *= s;
        }
        lockActive = true;
        lockU = u;
        lockV = v;
        lockHx = hx;
        lockHy = hy;
        ShowAimRect(u, v, hx, hy, true);
    }

    public void ClearLock()
    {
        lockActive = false;
        HideAimRect();
    }

    public void ShowAimRect(float u, float v, float hx, float hy, bool locked)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        if (r > maxAimRadiusMm)
        {
            float s = maxAimRadiusMm / r;
            u *= s;
            v *= s;
        }
        rectShown = true;
        if (fillMat == null) fillMat = aimFillRenderer.material;
        float cx = u * 0.001f;
        float cy = v * 0.001f;
        float ex = hx * 0.001f;
        float ey = hy * 0.001f;
        float z = -aimOffsetZ;
        aimFill.gameObject.SetActive(true);
        aimLine.gameObject.SetActive(true);
        aimFill.localPosition = new Vector3(cx, cy, z);
        aimFill.localScale = new Vector3(ex * 2f, ey * 2f, 1f);
        aimLine.SetPosition(0, new Vector3(cx - ex, cy - ey, z * 1.5f));
        aimLine.SetPosition(1, new Vector3(cx - ex, cy + ey, z * 1.5f));
        aimLine.SetPosition(2, new Vector3(cx + ex, cy + ey, z * 1.5f));
        aimLine.SetPosition(3, new Vector3(cx + ex, cy - ey, z * 1.5f));
        Color c = locked ? aimLockedColor : aimFreeColor;
        aimLine.startColor = c;
        aimLine.endColor = c;
        fillMat.color = new Color(c.r, c.g, c.b, aimFillAlpha);
    }

    public void HideAimRect()
    {
        rectShown = false;
        aimFill.gameObject.SetActive(false);
        aimLine.gameObject.SetActive(false);
    }

    public bool IsRectShown() { return rectShown; }
}
