using UdonSharp;
using UnityEngine;

// Applies a packed loadout (barrel material, flight shape/material, colour) to one dart model.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartVisual : UdonSharpBehaviour
{
    public SnpfDartLoadout loadout;
    public MeshFilter flightFilter;
    public MeshFilter barrelFilter;
    public MeshFilter accentFilter;
    public Renderer barrelRenderer;
    public Renderer shaftRenderer;
    public Renderer flightRenderer;
    public Renderer accentRenderer;

    [System.NonSerialized] public int appliedPacked = -1;

    private Material shaftMat;
    private Material flightMat;
    private Material accentMat;
    private bool inited;

    private void EnsureInit()
    {
        if (inited) return;
        inited = true;
        shaftMat = shaftRenderer.material;
        flightMat = flightRenderer.material;
        accentMat = accentRenderer.material;
    }

    public void Apply(int packed)
    {
        if (packed == appliedPacked) return;
        appliedPacked = packed;
        EnsureInit();
        int b = loadout.GetBarrel(packed);
        int s = loadout.GetShape(packed);
        int m = loadout.GetFMat(packed);
        Color c = loadout.Rgb18ToColor(loadout.GetRgb18(packed));
        barrelRenderer.sharedMaterial = loadout.barrelMaterials[b];
        barrelFilter.sharedMesh = loadout.barrelMeshes[b];
        accentFilter.sharedMesh = loadout.accentMeshes[b];
        flightFilter.sharedMesh = loadout.flightMeshes[s];
        flightMat.color = c;
        flightMat.SetFloat("_Glossiness", loadout.fmatGloss[m]);
        shaftMat.color = new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, 1f);
        accentMat.color = AccentFor(c);
    }

    // Same colour with the hue nudged by 0.08 and a little more value, so the barrel rings always match the flights.
    private Color AccentFor(Color c)
    {
        float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        float min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
        float d = max - min;
        float h = 0f;
        if (d > 0.00001f)
        {
            if (max == c.r) h = ((c.g - c.b) / d) / 6f;
            else if (max == c.g) h = (2f + (c.b - c.r) / d) / 6f;
            else h = (4f + (c.r - c.g) / d) / 6f;
        }
        float sat = max > 0.00001f ? d / max : 0f;
        h = Mathf.Repeat(h + 0.08f, 1f);
        sat = Mathf.Clamp01(sat * 0.9f);
        float val = Mathf.Clamp01(max * 1.1f + 0.05f);
        float hh = h * 6f;
        int sector = (int)Mathf.Floor(hh);
        float f = hh - sector;
        float p = val * (1f - sat);
        float q = val * (1f - sat * f);
        float t = val * (1f - sat * (1f - f));
        if (sector == 0) return new Color(val, t, p, 1f);
        if (sector == 1) return new Color(q, val, p, 1f);
        if (sector == 2) return new Color(p, val, t, 1f);
        if (sector == 3) return new Color(p, q, val, 1f);
        if (sector == 4) return new Color(t, p, val, 1f);
        return new Color(val, p, q, 1f);
    }
}
