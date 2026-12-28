using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;

// One hand dart on the pedestal: aiming, aim lock, release-velocity tracking and throw submission (local player only).
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartPickup : UdonSharpBehaviour
{
    public int slot;
    public SnpfDartsGame game;
    public SnpfDartBoard board;
    public SnpfDartBallistics ballistics;
    public SnpfDartVisual visual;
    public SnpfPowerMeter meter;
    public VRCPickup pickup;
    public VRCObjectSync objectSync;
    public GameObject meshRoot;
    public Collider grabCollider;
    public float velocityWindow = 0.09f;
    [Tooltip("VR: hold the grip while aiming and let go to throw (Auto Hold is switched off for VR users at runtime). Off = Auto Hold stays on and you tap grip to throw. Desktop always keeps Auto Hold.")]
    public bool vrHoldToThrow = true;
    [Tooltip("VR: aim along the line from your head through the dart instead of along the dart itself.")]
    public bool vrAimFromHead;

    private float[] bufT = new float[12];
    private Vector3[] bufP = new Vector3[12];
    private int bufHead;
    private int bufCount;
    private bool held;
    private bool isVR;
    private bool hasHit;
    private float hitU;
    private float hitV;
    private Vector3 rayO;
    private Vector3 rayD;
    private int packedHeld;

    private void Start()
    {
        enabled = false;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (vrHoldToThrow && Utilities.IsValid(lp) && lp.IsUserInVR()) pickup.AutoHold = VRC_Pickup.AutoHoldMode.No;
        if (Networking.IsOwner(gameObject))
        {
            objectSync.SetKinematic(true);
            objectSync.SetGravity(false);
        }
    }

    public override void OnPickup()
    {
        held = true;
        bufHead = 0;
        bufCount = 0;
        VRCPlayerApi lp = Networking.LocalPlayer;
        isVR = Utilities.IsValid(lp) && lp.IsUserInVR();
        packedHeld = game.GetThrowLoadout();
        ballistics.ComputeSetup(packedHeld);
        enabled = true;
        if (isVR && vrHoldToThrow) game.Hint("Point the dart at the board. Trigger locks the aim area. Swing and let go of the grip to throw.");
        else if (isVR) game.Hint("Point the dart at the board. Trigger locks the aim area. Swing and tap grip to throw.");
        else game.Hint("Look at the board. Click locks the aim area, then Drop to throw.");
    }

    private void Update()
    {
        if (!held)
        {
            enabled = false;
            return;
        }
        bufT[bufHead] = Time.time;
        bufP[bufHead] = transform.position;
        bufHead = (bufHead + 1) % 12;
        if (bufCount < 12) bufCount++;
        ComputeRay();
        hasHit = IntersectBoard();
        if (board.lockActive) board.ShowAimRect(board.lockU, board.lockV, board.lockHx, board.lockHy, true);
        else if (hasHit) board.ShowAimRect(hitU, hitV, ballistics.rectHx, ballistics.rectHy, false);
        else board.HideAimRect();
    }

    private void ComputeRay()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp) && (!isVR || vrAimFromHead))
        {
            VRCPlayerApi.TrackingData head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            rayO = head.position;
            if (isVR) rayD = (transform.position - head.position).normalized;
            else rayD = head.rotation * Vector3.forward;
        }
        else
        {
            rayO = transform.position;
            rayD = transform.forward;
        }
    }

    private bool IntersectBoard()
    {
        Vector3 o = board.WorldToBoardM(rayO);
        Vector3 d = board.WorldToBoardDirM(rayD);
        if (d.z < 0.02f) return false;
        float t = -o.z / d.z;
        if (t < 0f) return false;
        hitU = (o.x + d.x * t) * 1000f;
        hitV = (o.y + d.y * t) * 1000f;
        return true;
    }

    public override void OnPickupUseDown()
    {
        if (!held) return;
        if (board.lockActive)
        {
            board.ClearLock();
            meter.Hide();
            pickup.PlayHaptics();
            game.Hint("Aim cleared.");
            return;
        }
        if (!hasHit)
        {
            game.Hint("Point at the board first.");
            return;
        }
        board.LockAim(hitU, hitV, ballistics.rectHx, ballistics.rectHy);
        pickup.PlayHaptics();
        if (isVR)
        {
            game.Hint("Aim locked. Throw!");
        }
        else
        {
            meter.Show();
            game.Hint("Aim locked. Drop to throw when the marker is in the middle.");
        }
    }

    public override void OnDrop()
    {
        if (!held) return;
        held = false;
        enabled = false;
        Release();
    }

    private Vector3 ReleaseVelocity()
    {
        if (bufCount < 2) return Vector3.zero;
        int newest = (bufHead + 11) % 12;
        int oldest = newest;
        for (int i = 1; i < bufCount; i++)
        {
            int idx = (newest - i + 12) % 12;
            if (bufT[newest] - bufT[idx] > velocityWindow) break;
            oldest = idx;
        }
        float dt = bufT[newest] - bufT[oldest];
        if (dt < 0.01f) return Vector3.zero;
        return (bufP[newest] - bufP[oldest]) / dt;
    }

    private void Release()
    {
        bool locked = board.lockActive;
        float q = 0f;
        if (!isVR) q = meter.GetQuality();
        meter.Hide();
        Vector3 vRel = ReleaseVelocity();
        Vector3 p0 = transform.position;
        if (!game.CanLocalThrow(slot))
        {
            ReturnToSlot();
            return;
        }
        if (isVR && vRel.magnitude < ballistics.minThrowSpeed)
        {
            ReturnToSlot();
            return;
        }
        if (!isVR && !locked)
        {
            game.Hint("Click to lock your aim first, then Drop to throw.");
            ReturnToSlot();
            return;
        }
        if (game.IsFoul())
        {
            game.Hint("Foul! Step behind the line.");
            pickup.PlayHaptics();
            ReturnToSlot();
            return;
        }
        if (locked) ballistics.SolveAssisted(p0, vRel, isVR, q, board.lockU, board.lockV, board.lockHx, board.lockHy, packedHeld);
        else ballistics.SolveFree(p0, vRel, packedHeld);
        if (!ballistics.outValid)
        {
            game.Hint("Throw towards the board.");
            ReturnToSlot();
            return;
        }
        int land = board.PackLand(ballistics.outU, ballistics.outV);
        int code = board.ScoreAt(ballistics.outU, ballistics.outV);
        int seed = Random.Range(1, 2000000000);
        SetState(false, false);
        ReturnToSlot();
        game.SubmitLocalThrow(slot, p0, ballistics.outVLaunch, ballistics.outT, land, seed, packedHeld, code, ballistics.debugText);
    }

    private void ReturnToSlot()
    {
        if (Networking.IsOwner(gameObject)) objectSync.Respawn();
        if (!board.lockActive) board.HideAimRect();
    }

    public void ResetToSlot()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp) && !Networking.IsOwner(gameObject)) Networking.SetOwner(lp, gameObject);
        objectSync.Respawn();
    }

    public void ForceDrop()
    {
        if (!held) return;
        held = false;
        enabled = false;
        meter.Hide();
        pickup.Drop();
    }

    public void SetState(bool visible, bool usable)
    {
        meshRoot.SetActive(visible);
        grabCollider.enabled = usable;
        pickup.pickupable = usable;
    }
}
