using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-left banner: whose turn it is, check warnings, ability targeting help, and short notices such as "That knight is frozen".
/// </summary>
public class TurnBannerUI : MonoBehaviour, IHudPart
{
    private static TurnBannerUI instance;

    private GameMaster gm;
    private RectTransform panel;
    private Text heading, detail;
    private Image edge;
    private string notice;
    private float noticeLeft;

    /// <summary>Show a short message under the turn for a couple of seconds.</summary>
    public static void Notice(string message)
    {
        if (instance == null) return;
        instance.notice = message; instance.noticeLeft = 2.6f;
    }

    void Start()
    {
        instance = this; gm = GetComponent<GameMaster>(); BuildHud();
    }

    public void BuildHud()
    {
        bool tall = UIKit.Portrait;
        panel = UIKit.Pin(UIKit.HudRoot, "TurnBanner", new Vector2(0, 1), new Vector2(28, -28), new Vector2(tall ? 600 : UIKit.Compact ? 372 : 520, 100));
        UIKit.Panel(panel, UIKit.PlainEdge).raycastTarget = false; edge = panel.Find("Edge").GetComponent<Image>();
        UIKit.Column(panel, 2, UIKit.Compact ? 14 : 20); UIKit.FitHeight(panel);
        heading = UIKit.Label(panel, "Heading", "", UIKit.Compact ? 29 : 38, UIKit.Gold, TextAnchor.MiddleLeft, false, true);
        detail = UIKit.Label(panel, "Detail", "", UIKit.Compact ? 24 : 26, UIKit.Ink);
        panel.gameObject.SetActive(false);
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void Update()
    {
        if (gm == null || panel == null) return;
        bool playing = gm.isSetupComplete && !gm.isDraftPhase && !gm.IsGameOver;
        if (panel.gameObject.activeSelf != playing) panel.gameObject.SetActive(playing);
        if (!playing) return;

        bool white = gm.currentMove == ChessConstants.WHITE;
        bool check = gm.currentGameState == GameState.WhiteInCheck || gm.currentGameState == GameState.BlackInCheck;
        bool casting = gm.abilityExecutor != null && gm.abilityExecutor.isInAbilityMode && gm.selectedPiece != null && gm.selectedPiece.elementalPiece != null;
        string side = white ? "White" : "Black";
        Set(heading, casting ? AbilityInfo.GetActiveName(gm.selectedPiece.elementalPiece.elementId, gm.selectedPiece.piece) : check ? "Check" : side + " to move");
        heading.color = check && !casting ? UIKit.Bad : UIKit.Gold;
        edge.color = casting ? ElementalStyle.UIColor(gm.selectedPiece.elementalPiece.elementId) : check ? UIKit.DangerEdge : ElementalStyle.ArmyColor(gm.currentMove);

        if (noticeLeft > 0) { noticeLeft -= Time.deltaTime; Set(detail, notice); return; }
        if (casting) Set(detail, PlatformDetector.IsMobile ? "Tap a highlighted square, or Cancel" : "Click a highlighted square. Q or right-click cancels");
        else if (check) Set(detail, side + "'s king is under attack");
        else Set(detail, "Turn " + (gm.turnNumber / 2 + 1) + Who());
    }

    private string Who()
    {
        if (gm.networkController != null) return gm.networkController.IsRemotePlayerTurn() ? ", waiting for your opponent" : ", your move";
        if (MatchConfig.isAIMatch) return gm.currentMove == MatchConfig.aiColor ? ", the AI is thinking" : ", your move";
        return "";
    }

    private static void Set(Text t, string s) { if (t.text != s) t.text = s; }
}
