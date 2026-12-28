using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

// Game state machine + rules (301, 501, Around the World). Manual sync; the owner runs the rules, thrower resolves the throw.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class SnpfDartsGame : UdonSharpBehaviour
{
    [Header("Links")]
    public SnpfDartBoard board;
    public SnpfDartLoadout loadout;
    public SnpfDartBallistics ballistics;
    public SnpfDartPedestal pedestal;
    public SnpfDartsPanel panel;
    public SnpfDartsScoreboard scoreboard;
    public Transform ocheLine;

    [Header("Rules")]
    public int maxPlayers = 4;
    public float turnEndDelay = 3f;
    public float shotLead = 0.12f;
    public float foulTolerance = 0.15f;

    [UdonSynced, HideInInspector] public int gameState;
    [UdonSynced, HideInInspector] public int mode;
    [UdonSynced, HideInInspector] public int optFlags = 6;
    [UdonSynced, HideInInspector] public int playerCount;
    [UdonSynced, HideInInspector] public int[] playerIds = new int[8];
    [UdonSynced, HideInInspector] public int[] pScore = new int[8];
    [UdonSynced, HideInInspector] public int[] pTurnStart = new int[8];
    [UdonSynced, HideInInspector] public int[] pFlags = new int[8];
    [UdonSynced, HideInInspector] public int[] pDarts = new int[8];
    [UdonSynced, HideInInspector] public int[] pLastTurn = new int[8];
    [UdonSynced, HideInInspector] public int currentIdx;
    [UdonSynced, HideInInspector] public int dartsThisTurn;
    [UdonSynced, HideInInspector] public int appliedDarts;
    [UdonSynced, HideInInspector] public int usedMask;
    [UdonSynced, HideInInspector] public int turnSeq;
    [UdonSynced, HideInInspector] public int roundNo;
    [UdonSynced, HideInInspector] public int lastEvent;
    [UdonSynced, HideInInspector] public int winnerIdx = -1;
    [UdonSynced, HideInInspector] public bool pendingEnd;
    [UdonSynced, HideInInspector] public double turnEndAt;
    [UdonSynced, HideInInspector] public int[] shotLand = new int[3];
    [UdonSynced, HideInInspector] public int[] shotScore = new int[3];
    [UdonSynced, HideInInspector] public int[] shotLoadout = new int[3];
    [UdonSynced, HideInInspector] public int[] shotSeed = new int[3];
    [UdonSynced, HideInInspector] public float[] shotT = new float[3];
    [UdonSynced, HideInInspector] public Vector3[] shotP0 = new Vector3[3];
    [UdonSynced, HideInInspector] public Vector3[] shotV = new Vector3[3];
    [UdonSynced, HideInInspector] public double[] shotTime = new double[3];

    [System.NonSerialized] public string lastDebug = "";
    [System.NonSerialized] public int uiVersion;

    private int localTurnSeq = -1;
    private int localState = -1;
    private int localUsedMask;
    private int visualLoadout = -1;
    private float pollTimer;

    private void Start()
    {
        RefreshAll();
    }

    // ---------- queries ----------

    public bool IsLobby() { return gameState == 0; }
    public bool IsPlaying() { return gameState == 1; }
    public bool IsFinished() { return gameState == 2; }
    public bool OptDoubleIn() { return (optFlags & 1) != 0; }
    public bool OptDoubleOut() { return (optFlags & 2) != 0; }
    public bool OptFoul() { return (optFlags & 4) != 0; }
    public bool OptKeepLock() { return (optFlags & 8) != 0; }
    public int SeatCount() { return Mathf.Clamp(maxPlayers, 1, 8); }

    public int IndexOfPlayer(int pid)
    {
        for (int i = 0; i < playerCount; i++)
        {
            if (playerIds[i] == pid) return i;
        }
        return -1;
    }

    public int LocalIndex()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return -1;
        return IndexOfPlayer(lp.playerId);
    }

    public bool IsLocalInGame() { return LocalIndex() >= 0; }

    public bool IsLocalPlayersTurn()
    {
        return gameState == 1 && currentIdx >= 0 && currentIdx < playerCount && LocalIndex() == currentIdx;
    }

    public bool IsHost()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        return playerCount > 0 && Utilities.IsValid(lp) && playerIds[0] == lp.playerId;
    }

    public int GetThrowLoadout() { return loadout.GetLocalLoadout(); }

    public int GetCurrentLoadout()
    {
        if (gameState != 1 || currentIdx < 0 || currentIdx >= playerCount) return loadout.GetLocalLoadout();
        return loadout.GetPlayerLoadout(VRCPlayerApi.GetPlayerById(playerIds[currentIdx]));
    }

    public bool CanLocalThrow(int slot)
    {
        if (!IsLocalPlayersTurn() || pendingEnd) return false;
        return (((usedMask | localUsedMask) >> slot) & 1) == 0;
    }

    public bool IsFoul()
    {
        if (!OptFoul() || ocheLine == null) return false;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return false;
        return ocheLine.InverseTransformPoint(lp.GetPosition()).z > foulTolerance;
    }

    public void Hint(string text)
    {
        if (panel != null) panel.ShowHint(text);
    }

    // ---------- display text ----------

    public string GetModeName()
    {
        if (mode == 0) return "301";
        if (mode == 1) return "501";
        return "Around the World";
    }

    public string GetPlayerName(int i)
    {
        if (i < 0 || i >= playerCount) return "";
        VRCPlayerApi p = VRCPlayerApi.GetPlayerById(playerIds[i]);
        if (!Utilities.IsValid(p)) return "(left)";
        return p.displayName;
    }

    public string GetScoreText(int i)
    {
        if (i < 0 || i >= playerCount) return "";
        if (mode == 2) return pScore[i] > 20 ? "BULL" : pScore[i].ToString();
        if (gameState >= 1 && OptDoubleIn() && (pFlags[i] & 1) == 0) return pScore[i].ToString() + " D-in";
        return pScore[i].ToString();
    }

    public string GetStatusText()
    {
        if (gameState == 0) return "Lobby: " + playerCount.ToString() + "/" + SeatCount().ToString() + " players";
        if (gameState == 2) return GetPlayerName(winnerIdx) + " wins!";
        return GetPlayerName(currentIdx) + "'s turn  -  dart " + Mathf.Min(appliedDarts + 1, 3).ToString() + "/3";
    }

    public string GetBannerText()
    {
        if (gameState == 2) return GetPlayerName(winnerIdx) + " wins " + GetModeName() + "!";
        if (gameState != 1) return "";
        if (lastEvent == 1) return GetPlayerName(currentIdx) + ": BUST";
        if (appliedDarts > 0)
        {
            int i = appliedDarts - 1;
            return GetPlayerName(currentIdx) + ": " + board.Label(shotScore[i]) + " (" + board.PointsOf(shotScore[i]).ToString() + ")";
        }
        return "";
    }

    // ---------- requests (any client -> owner) ----------

    public void RequestJoin() { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_Join)); }
    public void RequestLeave() { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_Leave)); }
    public void RequestSetMode(int m) { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_SetMode), m); }
    public void RequestSetFlags(int f) { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_SetFlags), f); }
    public void RequestStart() { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_Start)); }
    public void RequestEnd() { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_End)); }
    public void RequestSkip() { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_Skip)); }

    public void SubmitLocalThrow(int slot, Vector3 p0, Vector3 vL, float t, int land, int seed, int packed, int code, string dbg)
    {
        localUsedMask |= (1 << slot);
        lastDebug = dbg;
        int usedNow = usedMask | localUsedMask;
        int idx = Mathf.Clamp((usedNow & 1) + ((usedNow >> 1) & 1) + ((usedNow >> 2) & 1) - 1, 0, 2);
        float u = board.LandU(land);
        float v = board.LandV(land);
        board.shots[idx].Launch(p0, vL, t, Networking.GetServerTimeInSeconds(), board.BoardToWorld(u, v), board.SticksAt(u, v), seed, packed, ballistics.WobbleFor(packed));
        if (!OptKeepLock()) board.ClearLock();
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NC_SubmitThrow), slot, p0, vL, t, land, seed, packed, code);
        if (panel != null) panel.RefreshDebug();
    }

    public void OnLocalLoadoutChanged()
    {
        RefreshHands();
        if (panel != null) panel.RefreshDarts();
    }

    // ---------- owner-side network events ----------

    private VRCPlayerApi GetCaller()
    {
        VRCPlayerApi p = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(p)) p = Networking.LocalPlayer;
        return p;
    }

    private bool IsHostPlayer(VRCPlayerApi p)
    {
        return playerCount > 0 && Utilities.IsValid(p) && playerIds[0] == p.playerId;
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void NC_Join()
    {
        if (!Networking.IsOwner(gameObject)) return;
        VRCPlayerApi p = GetCaller();
        if (!Utilities.IsValid(p) || gameState != 0) return;
        if (IndexOfPlayer(p.playerId) >= 0 || playerCount >= SeatCount()) return;
        playerIds[playerCount] = p.playerId;
        playerCount++;
        Commit();
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void NC_Leave()
    {
        if (!Networking.IsOwner(gameObject)) return;
        VRCPlayerApi p = GetCaller();
        if (!Utilities.IsValid(p)) return;
        int idx = IndexOfPlayer(p.playerId);
        if (idx < 0) return;
        RemoveAt(idx);
        Commit();
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void NC_SetMode(int m)
    {
        if (!Networking.IsOwner(gameObject) || gameState != 0 || !IsHostPlayer(GetCaller())) return;
        mode = Mathf.Clamp(m, 0, 2);
        Commit();
    }

    [NetworkCallable(maxEventsPerSecond: 5)]
    public void NC_SetFlags(int f)
    {
        if (!Networking.IsOwner(gameObject) || gameState == 1 || !IsHostPlayer(GetCaller())) return;
        optFlags = f & 15;
        Commit();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void NC_Start()
    {
        if (!Networking.IsOwner(gameObject) || gameState != 0 || playerCount < 1 || !IsHostPlayer(GetCaller())) return;
        int start = 1;
        if (mode == 0) start = 301;
        else if (mode == 1) start = 501;
        for (int i = 0; i < 8; i++)
        {
            pScore[i] = start;
            pTurnStart[i] = start;
            pFlags[i] = 0;
            pDarts[i] = 0;
            pLastTurn[i] = 0;
        }
        gameState = 1;
        winnerIdx = -1;
        roundNo = 1;
        BeginTurn(0);
        Commit();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void NC_End()
    {
        if (!Networking.IsOwner(gameObject) || !IsHostPlayer(GetCaller())) return;
        ResetToLobby();
        Commit();
    }

    [NetworkCallable(maxEventsPerSecond: 3)]
    public void NC_Skip()
    {
        if (!Networking.IsOwner(gameObject) || gameState != 1 || !IsHostPlayer(GetCaller())) return;
        AdvanceTurn();
    }

    [NetworkCallable(maxEventsPerSecond: 8)]
    public void NC_SubmitThrow(int slot, Vector3 p0, Vector3 vL, float t, int land, int seed, int packed, int code)
    {
        if (!Networking.IsOwner(gameObject)) return;
        VRCPlayerApi p = GetCaller();
        if (!Utilities.IsValid(p) || gameState != 1 || pendingEnd) return;
        if (currentIdx < 0 || currentIdx >= playerCount || playerIds[currentIdx] != p.playerId) return;
        if (dartsThisTurn >= 3 || slot < 0 || slot > 2 || ((usedMask >> slot) & 1) != 0) return;
        if (!loadout.IsValidPacked(packed)) packed = loadout.DefaultLoadout();
        code = Mathf.Clamp(code, 0, 103);
        int i = dartsThisTurn;
        shotP0[i] = p0;
        shotV[i] = vL;
        shotT[i] = Mathf.Clamp(t, 0.1f, 2f);
        shotLand[i] = land;
        shotSeed[i] = seed;
        shotLoadout[i] = packed;
        shotScore[i] = code;
        shotTime[i] = Networking.GetServerTimeInSeconds() + shotLead;
        usedMask |= (1 << slot);
        dartsThisTurn++;
        pDarts[currentIdx]++;
        Commit();
    }

    // Rules run when a dart lands (not when it is thrown), so every display changes on impact.
    private void ApplyLandedDarts()
    {
        bool changed = false;
        while (gameState == 1 && !pendingEnd && appliedDarts < dartsThisTurn)
        {
            int i = appliedDarts;
            float flown = (float)Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(), shotTime[i]);
            if (flown < shotT[i]) break;
            appliedDarts++;
            ApplyRules(shotScore[i]);
            if (gameState == 1 && (lastEvent == 1 || appliedDarts >= 3))
            {
                pendingEnd = true;
                turnEndAt = shotTime[i] + shotT[i] + turnEndDelay;
            }
            changed = true;
        }
        if (changed) Commit();
    }

    // ---------- rules ----------

    private void ApplyRules(int code)
    {
        int idx = currentIdx;
        int seg = code >> 2;
        int mult = code & 3;
        lastEvent = 0;
        if (mode == 2)
        {
            int target = pScore[idx];
            bool hit = mult > 0 && (target <= 20 ? seg == target : seg == 25);
            if (hit)
            {
                pScore[idx] = target + 1;
                if (target >= 21) Win(idx);
            }
            return;
        }
        bool inGame = (pFlags[idx] & 1) != 0 || !OptDoubleIn();
        if (!inGame && mult == 2)
        {
            pFlags[idx] = pFlags[idx] | 1;
            inGame = true;
        }
        if (!inGame) return;
        int rem = pScore[idx] - seg * mult;
        bool bust = rem < 0;
        if (!bust && OptDoubleOut())
        {
            if (rem == 1) bust = true;
            else if (rem == 0 && mult != 2) bust = true;
        }
        if (bust)
        {
            pScore[idx] = pTurnStart[idx];
            lastEvent = 1;
            return;
        }
        pScore[idx] = rem;
        if (rem == 0) Win(idx);
    }

    private void Win(int idx)
    {
        gameState = 2;
        winnerIdx = idx;
        lastEvent = 2;
        pendingEnd = false;
    }

    private void BeginTurn(int idx)
    {
        currentIdx = idx;
        dartsThisTurn = 0;
        appliedDarts = 0;
        usedMask = 0;
        pendingEnd = false;
        lastEvent = 0;
        pTurnStart[idx] = pScore[idx];
        turnSeq++;
        for (int i = 0; i < 3; i++) shotSeed[i] = 0;
    }

    private void AdvanceTurn()
    {
        if (gameState != 1 || playerCount < 1) return;
        int cur = currentIdx;
        if (mode == 2) pLastTurn[cur] = pScore[cur] - pTurnStart[cur];
        else pLastTurn[cur] = pTurnStart[cur] - pScore[cur];
        int next = (cur + 1) % playerCount;
        if (next <= cur) roundNo++;
        BeginTurn(next);
        Commit();
    }

    private void ResetToLobby()
    {
        gameState = 0;
        winnerIdx = -1;
        pendingEnd = false;
        dartsThisTurn = 0;
        appliedDarts = 0;
        usedMask = 0;
        lastEvent = 0;
        currentIdx = 0;
        roundNo = 0;
        turnSeq++;
        for (int i = 0; i < 3; i++) shotSeed[i] = 0;
        for (int i = 0; i < 8; i++)
        {
            pScore[i] = 0;
            pTurnStart[i] = 0;
            pFlags[i] = 0;
            pDarts[i] = 0;
            pLastTurn[i] = 0;
        }
    }

    private void RemoveAt(int idx)
    {
        if (idx < 0 || idx >= playerCount) return;
        bool wasCurrent = gameState == 1 && idx == currentIdx;
        for (int i = idx; i < playerCount - 1; i++)
        {
            playerIds[i] = playerIds[i + 1];
            pScore[i] = pScore[i + 1];
            pTurnStart[i] = pTurnStart[i + 1];
            pFlags[i] = pFlags[i + 1];
            pDarts[i] = pDarts[i + 1];
            pLastTurn[i] = pLastTurn[i + 1];
        }
        playerCount--;
        playerIds[playerCount] = 0;
        pScore[playerCount] = 0;
        if (playerCount == 0)
        {
            ResetToLobby();
            return;
        }
        if (gameState == 2)
        {
            if (winnerIdx == idx) winnerIdx = -1;
            else if (winnerIdx > idx) winnerIdx--;
            return;
        }
        if (gameState != 1) return;
        if (idx < currentIdx)
        {
            currentIdx--;
        }
        else if (wasCurrent)
        {
            if (currentIdx >= playerCount) roundNo++;
            BeginTurn(currentIdx >= playerCount ? 0 : currentIdx);
        }
    }

    private void Commit()
    {
        RequestSerialization();
        RefreshAll();
    }

    // ---------- every client ----------

    public override void OnDeserialization()
    {
        RefreshAll();
    }

    private void Update()
    {
        bool owner = Networking.IsOwner(gameObject);
        if (owner && gameState == 1 && !pendingEnd && appliedDarts < dartsThisTurn) ApplyLandedDarts();
        if (owner && pendingEnd && gameState == 1)
        {
            if (Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(), turnEndAt) >= 0.0) AdvanceTurn();
        }
        pollTimer -= Time.deltaTime;
        if (pollTimer > 0f) return;
        pollTimer = 1f;
        if (owner) Watchdog();
        if (gameState == 1 && GetCurrentLoadout() != visualLoadout) RefreshHands();
    }

    private void Watchdog()
    {
        for (int i = 0; i < playerCount; i++)
        {
            if (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(playerIds[i])))
            {
                RemoveAt(i);
                Commit();
                return;
            }
        }
    }

    public void RefreshAll()
    {
        uiVersion++;
        if (turnSeq != localTurnSeq || gameState != localState)
        {
            localTurnSeq = turnSeq;
            localState = gameState;
            localUsedMask = 0;
            board.ClearLock();
            pedestal.ForceDropAll();
            if (IsLocalPlayersTurn()) pedestal.ClaimAndReset();
        }
        RefreshShots();
        RefreshHands();
        if (scoreboard != null) scoreboard.Refresh();
        if (panel != null) panel.Refresh();
    }

    private void RefreshHands()
    {
        visualLoadout = GetCurrentLoadout();
        pedestal.Apply(gameState == 1, pendingEnd, IsLocalPlayersTurn(), usedMask | localUsedMask, visualLoadout);
    }

    private void RefreshShots()
    {
        bool show = gameState == 1 || gameState == 2;
        for (int i = 0; i < 3; i++)
        {
            SnpfDartShot sh = board.shots[i];
            if (!show || i >= dartsThisTurn)
            {
                if (sh.seed != 0) sh.Hide();
                continue;
            }
            if (sh.seed == shotSeed[i]) continue;
            float u = board.LandU(shotLand[i]);
            float v = board.LandV(shotLand[i]);
            Vector3 hit = board.BoardToWorld(u, v);
            bool sticks = board.SticksAt(u, v);
            float elapsed = (float)Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(), shotTime[i]);
            if (elapsed < shotT[i] + 0.3f) sh.Launch(shotP0[i], shotV[i], shotT[i], shotTime[i], hit, sticks, shotSeed[i], shotLoadout[i], ballistics.WobbleFor(shotLoadout[i]));
            else sh.ShowStuck(shotP0[i], shotV[i], shotT[i], hit, sticks, shotSeed[i], shotLoadout[i]);
        }
    }
}
