using UdonSharp;
using UnityEngine;

// Throw solver: aim rectangle size from the dart setup, hybrid aim-assist landing, free-flight physics, flight timing.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartBallistics : UdonSharpBehaviour
{
    [Header("Links")]
    public SnpfDartLoadout loadout;
    public SnpfDartBoard board;

    [Header("World")]
    public float gravity = 9.81f;
    public float airDensity = 1.2f;
    [Tooltip("1 = physical drag. Real dart drag is tiny, so >1 keeps flight shape/material noticeable.")]
    public float dragExaggeration = 4f;

    [Header("Aim rectangle (mm) for the reference setup")]
    public float refMassG = 25.6f;
    public float rectHx0 = 30f;
    public float rectHy0 = 70f;
    public float rectMinHx = 18f;
    public float rectMaxHx = 60f;
    public float rectMinHy = 40f;
    public float rectMaxHy = 130f;

    [Header("Throw quality mapping (VR)")]
    public float latTolDeg = 6f;
    public float speedIdeal = 5.5f;
    public float speedTol = 2.5f;
    public float vertGain = 1f;
    public float elevLimitDeg = 55f;
    public float minThrowSpeed = 1.2f;

    [Header("Desktop power meter")]
    public float desktopSpeed = 6.5f;
    public float meterGain = 1.5f;

    [Header("Setup effects")]
    public float ampExp = 1.2f;
    public float sigExp = 1f;
    public float massExp = 0.5f;
    public float matchK = 0.25f;
    public float sigU0 = 6f;
    public float sigV0 = 9f;
    public float biasGain = 3f;
    public float softP = 3f;
    public float wobbleBaseDeg = 3.5f;
    public float maxFlightTime = 1.5f;

    [System.NonSerialized] public bool outValid;
    [System.NonSerialized] public float outU;
    [System.NonSerialized] public float outV;
    [System.NonSerialized] public float outT;
    [System.NonSerialized] public Vector3 outVLaunch;
    [System.NonSerialized] public float rectHx;
    [System.NonSerialized] public float rectHy;
    [System.NonSerialized] public float ampl;
    [System.NonSerialized] public float sigmaU;
    [System.NonSerialized] public float sigmaV;
    [System.NonSerialized] public float kSet;
    [System.NonSerialized] public string debugText = "";

    private float kRef;
    private bool refReady;

    private void EnsureRef()
    {
        if (refReady) return;
        refReady = true;
        loadout.ComputeStats(loadout.PackLoadout(3, 0, 1, 0));
        kRef = airDensity * loadout.sCdA / (2f * loadout.sMassKg) * dragExaggeration;
    }

    public void ComputeSetup(int packed)
    {
        EnsureRef();
        loadout.ComputeStats(packed);
        float mass = loadout.sTotalG;
        kSet = airDensity * loadout.sCdA / (2f * loadout.sMassKg) * dragExaggeration;
        ampl = Mathf.Pow(1f / loadout.sStability, ampExp);
        float match = loadout.sAreaEff / Mathf.Max(0.2f, mass / refMassG);
        float matchPen = 1f + matchK * Mathf.Abs(Mathf.Log(match));
        float sigRatio = Mathf.Pow(loadout.sAreaEff, sigExp) * Mathf.Pow(refMassG / mass, massExp) * matchPen * loadout.sFlutter;
        float rs = Mathf.Clamp(0.5f * ampl + 0.5f * sigRatio, 0.6f, 1.8f);
        rectHx = Mathf.Clamp(rectHx0 * rs, rectMinHx, rectMaxHx);
        rectHy = Mathf.Clamp(rectHy0 * rs, rectMinHy, rectMaxHy);
        sigmaU = sigU0 * sigRatio;
        sigmaV = sigV0 * sigRatio;
    }

    private float SoftClamp(float x)
    {
        return x / Mathf.Pow(1f + Mathf.Pow(Mathf.Abs(x), softP), 1f / softP);
    }

    private float Gauss()
    {
        float u1 = Mathf.Max(Random.value, 0.0001f);
        float u2 = Random.value;
        float g = Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(6.2831853f * u2);
        return Mathf.Clamp(g, -2.2f, 2.2f);
    }

    private float WrapPi(float x)
    {
        while (x > Mathf.PI) x -= 6.2831853f;
        while (x < -Mathf.PI) x += 6.2831853f;
        return x;
    }

    private float FlightTime(float k, float d, float v0)
    {
        v0 = Mathf.Max(v0, 0.5f);
        float kd = k * d;
        if (kd < 0.00001f) return d / v0;
        return (Mathf.Exp(kd) - 1f) / (k * v0);
    }

    private string Fmt(float x)
    {
        return (Mathf.Round(x * 10f) * 0.1f).ToString();
    }

    public void SolveAssisted(Vector3 p0W, Vector3 vRelW, bool vr, float meterQ, float lockU, float lockV, float hx, float hy, int packed)
    {
        outValid = false;
        ComputeSetup(packed);
        Vector3 p0L = board.WorldToBoardM(p0W);
        float dz = -p0L.z;
        if (dz < 0.3f) return;
        float cx = lockU * 0.001f;
        float offU;
        float offV;
        float sUse;
        if (vr)
        {
            Vector3 vL = board.WorldToBoardDirM(vRelW);
            float aimAz = Mathf.Atan2(cx - p0L.x, dz);
            float velAz = Mathf.Atan2(vL.x, vL.z);
            offU = WrapPi(velAz - aimAz) / (latTolDeg * Mathf.Deg2Rad);
            offV = (Mathf.Max(vL.z, 0.01f) - speedIdeal) / speedTol * vertGain;
            float elev = Mathf.Atan2(vL.y, Mathf.Sqrt(vL.x * vL.x + vL.z * vL.z));
            if (Mathf.Abs(elev) > elevLimitDeg * Mathf.Deg2Rad) offV += Mathf.Sign(elev) * 1.5f;
            sUse = Mathf.Clamp(vRelW.magnitude, 3f, 12f);
        }
        else
        {
            offU = 0f;
            offV = meterQ * meterGain;
            sUse = desktopSpeed * (1f + 0.12f * meterQ);
        }
        offU *= ampl;
        offV *= ampl;
        float dH = Mathf.Sqrt((cx - p0L.x) * (cx - p0L.x) + dz * dz);
        float tSet = FlightTime(kSet, dH, sUse);
        float tRef = FlightTime(kRef, dH, sUse);
        float biasV = -0.5f * gravity * (tSet * tSet - tRef * tRef) * 1000f * biasGain;
        float dU = offU * hx + Gauss() * sigmaU;
        float dV = offV * hy + biasV + Gauss() * sigmaV;
        float fu = lockU + hx * SoftClamp(dU / hx);
        float fv = lockV + hy * SoftClamp(dV / hy);
        debugText = "Assisted " + (vr ? "VR" : "Desktop") + " speed " + Fmt(sUse) + " m/s, offU " + Fmt(offU) + ", offV " + Fmt(offV)
            + ", bias " + Fmt(biasV) + " mm, rect " + Fmt(hx * 2f) + "x" + Fmt(hy * 2f) + " mm, land " + Fmt(fu) + "," + Fmt(fv);
        Finish(p0W, fu, fv, sUse, 0f);
    }

    public void SolveFree(Vector3 p0W, Vector3 vW, int packed)
    {
        outValid = false;
        ComputeSetup(packed);
        Vector3 p = board.WorldToBoardM(p0W);
        Vector3 v = board.WorldToBoardDirM(vW);
        if (v.z < 0.5f || p.z > -0.3f) return;
        Vector3 gL = board.WorldToBoardDirM(new Vector3(0f, -gravity, 0f));
        float dt = 1f / 240f;
        float t = 0f;
        bool hit = false;
        Vector3 hp = Vector3.zero;
        int steps = (int)(maxFlightTime / dt);
        for (int i = 0; i < steps; i++)
        {
            float sp = v.magnitude;
            v = v + (gL - kSet * sp * v) * dt;
            Vector3 pn = p + v * dt;
            if (pn.z >= 0f)
            {
                float f = (0f - p.z) / Mathf.Max(pn.z - p.z, 0.000001f);
                hp = p + (pn - p) * f;
                t += dt * f;
                hit = true;
                break;
            }
            p = pn;
            t += dt;
        }
        if (!hit) return;
        float fu = hp.x * 1000f + Gauss() * sigmaU;
        float fv = hp.y * 1000f + Gauss() * sigmaV;
        debugText = "Free throw speed " + Fmt(vW.magnitude) + " m/s, land " + Fmt(fu) + "," + Fmt(fv) + " mm";
        Finish(p0W, fu, fv, Mathf.Max(vW.magnitude, 3f), t);
    }

    private void Finish(Vector3 p0W, float u, float v, float sUse, float tOverride)
    {
        outU = Mathf.Clamp(Mathf.Round(u * 10f) * 0.1f, -1500f, 1500f);
        outV = Mathf.Clamp(Mathf.Round(v * 10f) * 0.1f, -1500f, 1500f);
        Vector3 hitW = board.BoardToWorld(outU, outV);
        float t = tOverride;
        if (t <= 0f)
        {
            Vector3 pl = board.WorldToBoardM(p0W);
            float dx = outU * 0.001f - pl.x;
            float dzz = -pl.z;
            t = FlightTime(kSet, Mathf.Sqrt(dx * dx + dzz * dzz), sUse);
        }
        t = Mathf.Clamp(t, 0.12f, maxFlightTime);
        outT = t;
        Vector3 g = new Vector3(0f, -gravity, 0f);
        outVLaunch = (hitW - p0W - 0.5f * g * t * t) / t;
        outValid = true;
    }

    public float WobbleFor(int packed)
    {
        loadout.ComputeStats(packed);
        return wobbleBaseDeg * loadout.sFlutter / loadout.sStability;
    }
}
