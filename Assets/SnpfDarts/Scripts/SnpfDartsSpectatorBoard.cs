using TMPro;
using UdonSharp;
using UnityEngine;

// Mirrors the shared game state (no authority or sync), so copies are free; "game" is filled in by SnpfSpectatorLinker.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartsSpectatorBoard : UdonSharpBehaviour
{
    public SnpfDartsGame game;
    public TextMeshProUGUI turnText;
    public TextMeshProUGUI modeText;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI scoreCaption;
    public TextMeshProUGUI[] dartTexts;
    public TextMeshProUGUI nextLabel;
    public TextMeshProUGUI nextText;

    private int shownVersion = -1;
    private bool unlinkedShown;

    private void Update()
    {
        if (game == null)
        {
            if (!unlinkedShown) ShowUnlinked();
            return;
        }
        unlinkedShown = false;
        int version = game.uiVersion;
        if (version == shownVersion) return;
        shownVersion = version;
        Render();
    }

    private void ShowUnlinked()
    {
        unlinkedShown = true;
        shownVersion = -1;
        turnText.text = "NO GAME";
        modeText.text = "";
        nameText.text = "NOT LINKED";
        scoreCaption.text = "SCORE";
        scoreText.text = "--";
        for (int i = 0; i < dartTexts.Length; i++) dartTexts[i].text = "-";
        nextLabel.text = "";
        nextText.text = "";
    }

    private void Render()
    {
        if (game.mode == 0) modeText.text = "301";
        else if (game.mode == 1) modeText.text = "501";
        else modeText.text = "ATW";

        int state = game.gameState;
        if (state == 1) RenderPlaying();
        else if (state == 2) RenderFinished();
        else RenderLobby();
    }

    private void RenderLobby()
    {
        int count = game.playerCount;
        turnText.text = "LOBBY " + count.ToString() + "/" + game.SeatCount().ToString();
        nameText.text = count > 0 ? "WAITING TO START" : "NO PLAYERS YET";
        scoreCaption.text = "SCORE";
        scoreText.text = "--";
        SetDarts(0);
        nextLabel.text = "HOST:";
        nextText.text = count > 0 ? game.GetPlayerName(0) : "-";
    }

    private void RenderPlaying()
    {
        int cur = game.currentIdx;
        turnText.text = "TURN " + game.roundNo.ToString();
        nameText.text = game.GetPlayerName(cur);
        if (game.mode == 2)
        {
            scoreCaption.text = "TARGET";
            scoreText.text = game.pScore[cur] > 20 ? "BULL" : game.pScore[cur].ToString();
        }
        else
        {
            scoreCaption.text = "SCORE";
            if (game.lastEvent == 1) scoreText.text = "<color=#FF5A5A>BUST</color>";
            else scoreText.text = game.pScore[cur].ToString();
        }
        SetDarts(game.appliedDarts);
        nextLabel.text = "UP NEXT:";
        if (game.playerCount > 1) nextText.text = game.GetPlayerName((cur + 1) % game.playerCount);
        else nextText.text = "-";
    }

    private void RenderFinished()
    {
        turnText.text = "FINISHED";
        string winner = game.GetPlayerName(game.winnerIdx);
        nameText.text = winner.Length > 0 ? winner : "-";
        scoreCaption.text = "RESULT";
        scoreText.text = "<color=#FFD54A>WIN</color>";
        SetDarts(game.appliedDarts);
        nextLabel.text = "HOST:";
        nextText.text = game.playerCount > 0 ? game.GetPlayerName(0) : "-";
    }

    private void SetDarts(int thrown)
    {
        for (int i = 0; i < dartTexts.Length; i++)
        {
            if (i < thrown && i < 3) dartTexts[i].text = game.board.ShortLabel(game.shotScore[i]);
            else dartTexts[i].text = "-";
        }
    }
}
