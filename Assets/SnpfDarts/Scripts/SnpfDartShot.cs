using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// Pooled thrown dart: flies a synced parabola (launch data + server time), sticks in the board or falls.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartShot : UdonSharpBehaviour
{
    public SnpfDartVisual visual;
    public GameObject meshRoot;
    public float embedDepth = 0.010f;
    public float wobbleHz = 7f;
    public float fallSeconds = 0.8f;

    [System.NonSerialized] public int seed;

    private int state;
    private Vector3 p0;
    private Vector3 vL;
    private Vector3 hitWorld;
    private float flightT;
    private double startTime;
    private float wobbleAmp;
    private float wobblePhase;
    private bool sticks;
    private Vector3 gVec = new Vector3(0f, -9.81f, 0f);

    private void Start()
    {
        enabled = false;
    }

    public void Launch(Vector3 p0In, Vector3 vLaunch, float t, double serverStart, Vector3 hitW, bool stickIn, int seedIn, int packed, float wobble)
    {
        p0 = p0In;
        vL = vLaunch;
        flightT = Mathf.Max(t, 0.05f);
        startTime = serverStart;
        hitWorld = hitW;
        sticks = stickIn;
        seed = seedIn;
        wobbleAmp = wobble;
        wobblePhase = (seedIn % 628) * 0.01f;
        visual.Apply(packed);
        meshRoot.SetActive(true);
        state = 1;
        enabled = true;
        Evaluate(0f);
    }

    public void ShowStuck(Vector3 p0In, Vector3 vLaunch, float t, Vector3 hitW, bool stickIn, int seedIn, int packed)
    {
        p0 = p0In;
        vL = vLaunch;
        flightT = Mathf.Max(t, 0.05f);
        hitWorld = hitW;
        sticks = stickIn;
        seed = seedIn;
        visual.Apply(packed);
        if (!stickIn)
        {
            Hide();
            seed = seedIn;
            return;
        }
        meshRoot.SetActive(true);
        PlaceStuck();
        state = 2;
        enabled = false;
    }

    public void Hide()
    {
        state = 0;
        seed = 0;
        enabled = false;
        meshRoot.SetActive(false);
    }

    private void PlaceStuck()
    {
        Vector3 endDir = (vL + gVec * flightT).normalized;
        float roll = (seed % 360);
        transform.SetPositionAndRotation(hitWorld + endDir * embedDepth, Quaternion.LookRotation(endDir, Vector3.up) * Quaternion.Euler(0f, 0f, roll));
    }

    private void Evaluate(float t)
    {
        Vector3 pos = p0 + vL * t + 0.5f * gVec * t * t;
        Vector3 vel = vL + gVec * t;
        float env = 1f - t / flightT;
        float w = wobbleAmp * env * env * Mathf.Sin(wobbleHz * 6.2831853f * t + wobblePhase);
        Quaternion rot = Quaternion.LookRotation(vel.normalized, Vector3.up) * Quaternion.Euler(w, w * 0.7f, 0f);
        transform.SetPositionAndRotation(pos, rot);
    }

    private void Update()
    {
        if (state != 1 && state != 3)
        {
            enabled = false;
            return;
        }
        float t = (float)Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(), startTime);
        if (state == 1)
        {
            if (t >= flightT)
            {
                if (sticks)
                {
                    PlaceStuck();
                    state = 2;
                    enabled = false;
                }
                else
                {
                    state = 3;
                }
                return;
            }
            Evaluate(Mathf.Max(t, 0f));
        }
        else
        {
            float tf = t - flightT;
            if (tf > fallSeconds)
            {
                Hide();
                return;
            }
            Vector3 vel = vL + gVec * flightT;
            transform.position = hitWorld + vel * 0.15f * tf + 0.5f * gVec * tf * tf;
        }
    }
}
