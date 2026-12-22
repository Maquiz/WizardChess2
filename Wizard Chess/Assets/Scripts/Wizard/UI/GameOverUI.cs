using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Result screen: who won and how, with Rematch and Main menu.</summary>
public class GameOverUI : MonoBehaviour, IHudPart
{
    private GameMaster gm;
    private GameObject overlay;
    private Text heading, detail;
    private Button rematch;
    private float delay = -1;
    private KingDrama drama;

    void Start()
    {
        gm = GetComponent<GameMaster>(); BuildHud();
    }

    public void BuildHud()
    {
        RectTransform p = UIKit.Dialog(UIKit.HudRoot, "GameOverOverlay", " ", UIKit.Portrait ? 860 : 780, UIKit.FireEdge); overlay = p.parent.gameObject;
        heading = p.Find("Heading").GetComponent<Text>(); heading.fontSize = 66;
        detail = UIKit.Label(p, "Detail", "", 32, UIKit.Ink, TextAnchor.MiddleCenter);
        UIKit.Item(p, "Gap", 10);
        RectTransform row = UIKit.Item(p, "Buttons", 74); UIKit.Row(row, 18).childForceExpandWidth = true;
        rematch = UIKit.Button(row, "RematchButton", MatchConfig.isOnlineMatch ? "Find a new match" : "Rematch", ButtonStyle.Primary, OnRematch, 0, 31, 74); UIKit.Size(rematch, 74, -1, 1);
        UIKit.Size(UIKit.Button(row, "MainMenuButton", "Main menu", ButtonStyle.Plain, OnMainMenu, 0, 31, 74), 74, -1, 1);
        overlay.SetActive(false);
    }

    void Update()
    {
        if (gm == null || overlay == null || overlay.activeSelf || !gm.IsGameOver) return;
        // Checkmate and resignation play out first; the timer is only a safety net
        if (drama == null) drama = GetComponent<KingDrama>();
        if (delay < 0) delay = 9f;
        delay -= Time.deltaTime; if (delay > 0 && drama != null && !drama.Finished) return;
        bool white = gm.currentGameState == GameState.WhiteWins, black = gm.currentGameState == GameState.BlackWins;
        string loser = white ? "Black" : "White";
        if (white || black)
        {
            heading.text = (white ? "White" : "Black") + " wins";
            detail.text = gm.endedByResignation ? loser + " resigned" : "Checkmate in " + (gm.turnNumber / 2 + 1) + (gm.turnNumber / 2 == 0 ? " turn" : " turns");
        }
        else
        {
            heading.text = "Draw";
            detail.text = gm.currentGameState == GameState.Stalemate ? "Stalemate. " + (gm.currentMove == ChessConstants.WHITE ? "White" : "Black") + " has no legal move" : "Both players agreed";
        }
        overlay.transform.SetAsLastSibling(); overlay.SetActive(true); UIKit.Focus(rematch);
    }

    private void OnRematch()
    {
        if (MatchConfig.isOnlineMatch) { OnMainMenu(); return; }   // needs matchmaking again
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); // same decks
    }

    private void OnMainMenu()
    {
        if (PhotonConnectionManager.Instance != null) PhotonConnectionManager.Instance.Disconnect();
        MatchConfig.Clear();
        SceneManager.LoadScene("MainMenu");
    }
}
