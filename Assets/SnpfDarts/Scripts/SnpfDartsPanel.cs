using TMPro;
using UdonSharp;
using UnityEngine;

// Control panel logic. Tabs: 0 PLAY, 1 MY DARTS, 2 OPTIONS, 3 DEBUG. Buttons call OnButton(id) through SnpfUiRelay.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartsPanel : UdonSharpBehaviour
{
    [Header("Links")]
    public SnpfDartsGame game;
    public SnpfDartLoadout loadout;
    public SnpfDartBallistics ballistics;
    public SnpfDartVisual previewVisual;
    public Transform previewRoot;
    public GameObject previewMesh;
    public float previewSpin = 40f;
    public bool showDebug;

    [Header("Tabs")]
    public GameObject[] tabPages;
    public GameObject[] tabFrames;
    public GameObject debugTabButton;

    [Header("Texts")]
    public TextMeshProUGUI headerText;
    public TextMeshProUGUI hintText;
    public TextMeshProUGUI playersNames;
    public TextMeshProUGUI playersScores;
    public TextMeshProUGUI codeText;
    public TextMeshProUGUI codeStatusText;
    public TextMeshProUGUI statText;
    public TextMeshProUGUI debugText;
    public TextMeshProUGUI[] optionLabels;
    public TextMeshProUGUI[] statValues;
    public TMP_InputField codeInput;

    [Header("Play tab")]
    public GameObject[] modeFrames;
    public GameObject joinButton;
    public GameObject leaveButton;
    public GameObject startButton;
    public GameObject endButton;
    public GameObject skipButton;

    [Header("Darts tab")]
    public GameObject[] swatchFrames;
    public GameObject[] barrelFrames;
    public GameObject[] shapeFrames;
    public GameObject[] fmatFrames;
    public Transform[] statBars;

    private string[] optionNames = new string[] { "Double-in", "Double-out", "Foul line", "Keep aim lock" };
    private int tab;
    private float hintUntil;
    private float refCdA = 7.6e-5f;

    private void Start()
    {
        loadout.ComputeStats(loadout.PackLoadout(3, 0, 1, 0));
        refCdA = loadout.sCdA;
        if (debugTabButton != null) debugTabButton.SetActive(showDebug);
        SelectTab(0);
        RefreshDarts();
    }

    private void Update()
    {
        if (hintUntil > 0f && Time.time > hintUntil)
        {
            hintUntil = 0f;
            hintText.text = DefaultHint();
        }
        if (tab == 1 && previewRoot != null) previewRoot.Rotate(Vector3.up, previewSpin * Time.deltaTime);
    }

    private string DefaultHint()
    {
        if (!game.IsLocalInGame()) return game.IsLobby() ? "Open the PLAY tab and press Join." : "A game is in progress.";
        if (game.IsLobby()) return "Waiting for the host to start the game.";
        if (game.IsFinished()) return "Game over.";
        if (game.IsLocalPlayersTurn()) return "Your turn: pick up a dart from the pedestal.";
        return "Waiting for your turn.";
    }

    public void ShowHint(string text)
    {
        hintText.text = text;
        hintUntil = Time.time + 6f;
    }

    private void SelectTab(int t)
    {
        tab = t;
        for (int i = 0; i < tabPages.Length; i++)
        {
            tabPages[i].SetActive(i == t);
            tabFrames[i].SetActive(i == t);
        }
        if (previewMesh != null) previewMesh.SetActive(t == 1);
        if (t == 1) RefreshDarts();
    }

    public void OnButton(int id)
    {
        if (id >= 0 && id <= 3) { SelectTab(id); return; }
        if (id >= 10 && id <= 12) { game.RequestSetMode(id - 10); return; }
        if (id == 20) { game.RequestJoin(); return; }
        if (id == 21) { game.RequestLeave(); return; }
        if (id == 22) { game.RequestStart(); return; }
        if (id == 23) { game.RequestEnd(); return; }
        if (id == 24) { game.RequestSkip(); return; }
        if (id >= 30 && id <= 33)
        {
            if (!game.IsHost()) { ShowHint("Only the host can change options."); return; }
            game.RequestSetFlags(game.optFlags ^ (1 << (id - 30)));
            return;
        }
        int p = loadout.GetLocalLoadout();
        int b = loadout.GetBarrel(p);
        int s = loadout.GetShape(p);
        int m = loadout.GetFMat(p);
        int rgb = loadout.GetRgb18(p);
        if (id >= 40 && id <= 44) b = id - 40;
        else if (id >= 50 && id <= 54) s = id - 50;
        else if (id >= 60 && id <= 63) m = id - 60;
        else if (id >= 100 && id < 100 + loadout.swatches.Length) rgb = loadout.ColorToRgb18(loadout.swatches[id - 100]);
        else if (id == 70)
        {
            ApplyCode();
            return;
        }
        else return;
        if (b >= loadout.barrelMassG.Length || s >= loadout.shapeArea.Length || m >= loadout.fmatStability.Length) return;
        loadout.SetLocalLoadout(loadout.PackLoadout(b, s, m, rgb));
    }

    private void ApplyCode()
    {
        if (loadout.TryDecodeCode(codeInput.text))
        {
            loadout.SetLocalLoadout(loadout.decodedPacked);
            codeStatusText.text = "Code applied.";
        }
        else
        {
            codeStatusText.text = "Invalid code.";
        }
    }

    public void Refresh()
    {
        headerText.text = game.GetModeName() + "   |   " + game.GetStatusText();
        string names = "";
        string scores = "";
        int seats = game.SeatCount();
        for (int i = 0; i < seats; i++)
        {
            if (i < game.playerCount)
            {
                string open = "";
                string close = "";
                if (game.IsPlaying() && i == game.currentIdx)
                {
                    open = "<color=#FFD54A>";
                    close = "</color>";
                }
                names += open + (i + 1).ToString() + ". " + game.GetPlayerName(i) + close;
                scores += open + game.GetScoreText(i) + close;
            }
            else
            {
                names += "<color=#5F6368>- open -</color>";
            }
            if (i < seats - 1)
            {
                names += "\n";
                scores += "\n";
            }
        }
        playersNames.text = names;
        playersScores.text = scores;
        for (int i = 0; i < modeFrames.Length; i++) modeFrames[i].SetActive(game.mode == i);
        bool lobby = game.IsLobby();
        joinButton.SetActive(lobby && !game.IsLocalInGame() && game.playerCount < game.SeatCount());
        leaveButton.SetActive(game.IsLocalInGame());
        startButton.SetActive(lobby && game.IsHost());
        endButton.SetActive(!lobby && game.IsHost());
        skipButton.SetActive(game.IsPlaying() && game.IsHost());
        for (int i = 0; i < optionLabels.Length; i++)
        {
            bool on = ((game.optFlags >> i) & 1) != 0;
            optionLabels[i].text = optionNames[i] + ": " + (on ? "ON" : "OFF");
        }
        if (hintUntil <= 0f) hintText.text = DefaultHint();
        RefreshDebug();
    }

    public void RefreshDarts()
    {
        int p = loadout.GetLocalLoadout();
        previewVisual.Apply(p);
        int rgb = loadout.GetRgb18(p);
        for (int i = 0; i < swatchFrames.Length; i++) swatchFrames[i].SetActive(loadout.ColorToRgb18(loadout.swatches[i]) == rgb);
        for (int i = 0; i < barrelFrames.Length; i++) barrelFrames[i].SetActive(i == loadout.GetBarrel(p));
        for (int i = 0; i < shapeFrames.Length; i++) shapeFrames[i].SetActive(i == loadout.GetShape(p));
        for (int i = 0; i < fmatFrames.Length; i++) fmatFrames[i].SetActive(i == loadout.GetFMat(p));
        ballistics.ComputeSetup(p);
        float grams = loadout.sTotalG;
        float speed = Mathf.Clamp01(1f - (loadout.sCdA / refCdA - 0.65f) * 1.6f);
        float stability = Mathf.Clamp01((loadout.sStability - 0.5f) / 0.7f);
        float areaRatio = (ballistics.rectHx * ballistics.rectHy) / (ballistics.rectHx0 * ballistics.rectHy0);
        float precision = Mathf.Clamp01(1f - (areaRatio - 0.7f) / 1.5f);
        statBars[0].localScale = new Vector3(Mathf.Clamp01((grams - 16f) / 14f), 1f, 1f);
        statBars[1].localScale = new Vector3(speed, 1f, 1f);
        statBars[2].localScale = new Vector3(stability, 1f, 1f);
        statBars[3].localScale = new Vector3(precision, 1f, 1f);
        statValues[0].text = (Mathf.Round(grams * 10f) * 0.1f).ToString() + " g";
        statValues[1].text = Mathf.RoundToInt(speed * 100f).ToString();
        statValues[2].text = Mathf.RoundToInt(stability * 100f).ToString();
        statValues[3].text = Mathf.RoundToInt(precision * 100f).ToString();
        statText.text = "Barrel dia " + (Mathf.Round(loadout.sDiaMm * 10f) * 0.1f).ToString() + " mm    Aim strip "
            + Mathf.RoundToInt(ballistics.rectHx * 2f).ToString() + " x " + Mathf.RoundToInt(ballistics.rectHy * 2f).ToString() + " mm";
        codeText.text = "Code: " + loadout.EncodeCode(p);
    }

    public void RefreshDebug()
    {
        if (!showDebug) return;
        debugText.text = "Last throw:\n" + game.lastDebug + "\n\nRect: " + Mathf.RoundToInt(ballistics.rectHx * 2f).ToString() + " x "
            + Mathf.RoundToInt(ballistics.rectHy * 2f).ToString() + " mm, ampl " + (Mathf.Round(ballistics.ampl * 100f) * 0.01f).ToString();
    }
}
