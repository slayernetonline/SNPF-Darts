using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// Local-only desktop timing bar that floats in front of the player's head while the aim is locked.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfPowerMeter : UdonSharpBehaviour
{
    public GameObject visualRoot;
    public Transform marker;
    public float barWidth = 0.4f;
    public float cyclesPerSecond = 0.55f;
    public float deadZone = 0.12f;
    public Vector3 headOffset = new Vector3(0f, -0.14f, 0.6f);

    private bool active;
    private float startTime;

    private void Start()
    {
        visualRoot.SetActive(false);
        enabled = false;
    }

    public void Show()
    {
        active = true;
        startTime = Time.time;
        visualRoot.SetActive(true);
        enabled = true;
    }

    public void Hide()
    {
        active = false;
        visualRoot.SetActive(false);
        enabled = false;
    }

    public bool IsActive() { return active; }

    private float Phase()
    {
        float x = Mathf.Repeat((Time.time - startTime) * cyclesPerSecond * 2f, 2f);
        return x > 1f ? 2f - x : x;
    }

    // -1 = too slow (lands low), 0 = sweet spot, +1 = too fast (lands high)
    public float GetQuality()
    {
        float q = (Phase() - 0.5f) * 2f;
        float a = Mathf.Abs(q);
        if (a < deadZone) return 0f;
        return Mathf.Sign(q) * (a - deadZone) / (1f - deadZone);
    }

    private void LateUpdate()
    {
        if (!active) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp))
        {
            VRCPlayerApi.TrackingData head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            transform.SetPositionAndRotation(head.position + head.rotation * headOffset, head.rotation);
        }
        marker.localPosition = new Vector3((Phase() - 0.5f) * barWidth, 0f, 0f);
    }
}
