using TMPro;
using UdonSharp;
using UnityEngine;

// World-space scoreboard: header, player rows (names / scores / last turn) and a banner for the latest event.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartsScoreboard : UdonSharpBehaviour
{
    public SnpfDartsGame game;
    public TextMeshProUGUI headerText;
    public TextMeshProUGUI namesText;
    public TextMeshProUGUI scoresText;
    public TextMeshProUGUI lastText;
    public TextMeshProUGUI bannerText;

    public void Refresh()
    {
        headerText.text = game.GetModeName() + "    " + game.GetStatusText();
        string names = "";
        string scores = "";
        string last = "";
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
                else if (game.IsFinished() && i == game.winnerIdx)
                {
                    open = "<color=#7CFF8A>";
                    close = "</color>";
                }
                names += open + (i + 1).ToString() + ". " + game.GetPlayerName(i) + close;
                scores += open + game.GetScoreText(i) + close;
                if (game.gameState >= 1) last += "<color=#9AA0A6>last " + game.pLastTurn[i].ToString() + "</color>";
            }
            else
            {
                names += "<color=#5F6368>- open -</color>";
            }
            if (i < seats - 1)
            {
                names += "\n";
                scores += "\n";
                last += "\n";
            }
        }
        namesText.text = names;
        scoresText.text = scores;
        lastText.text = last;
        bannerText.text = game.GetBannerText();
    }
}
