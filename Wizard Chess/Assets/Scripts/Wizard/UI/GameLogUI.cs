using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Scrollable in-game log panel that displays moves, captures, abilities,
/// check/checkmate events. Sits on the right side of the screen.
/// Access via the static Log() method from anywhere.
/// Can be collapsed/expanded via toggle button.
/// </summary>
public class GameLogUI : MonoBehaviour, IHudPart
{
    private static GameLogUI instance;

    /// <summary>Whether the log takes up its corner of the screen. The camera leaves room for it.</summary>
    public static bool LogShown { get; private set; }

    private GameObject panelObj;
    private GameObject floatingToggleButton; // Shown when panel is collapsed
    private Text logText;
    private ScrollRect scrollRect;
    private List<string> entries = new List<string>();
    private bool needsScroll;
    private bool isExpanded = true;

    private GameMaster gm;

    public void Init(GameMaster gameMaster)
    {
        gm = gameMaster;
        instance = this;
        CreateUI();

        BuiltExpanded();
    }

    // Open where there is room for it, folded away on phones
    private void BuiltExpanded() { SetExpanded(!UIKit.Portrait && !UIKit.Compact); }

    public void BuildHud() { CreateUI(); RefreshText(); BuiltExpanded(); }

    /// <summary>Fold the log away, if it is open.</summary>
    public static void Collapse() { if (instance != null && instance.isExpanded) instance.SetExpanded(false); }

    void LateUpdate()
    {
        // Auto-scroll to bottom after new entries
        if (needsScroll && scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 0f;
            needsScroll = false;
        }
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>
    /// Toggle log panel expanded/collapsed state.
    /// </summary>
    public void ToggleExpanded()
    {
        SetExpanded(!isExpanded);
    }

    /// <summary>
    /// Set log panel expanded/collapsed state.
    /// </summary>
    public void SetExpanded(bool expanded)
    {
        isExpanded = expanded;

        // When collapsed, hide entire panel and show only floating toggle button
        if (panelObj != null)
        {
            panelObj.SetActive(isExpanded);
        }

        LogShown = isExpanded;
        if (floatingToggleButton != null)
        {
            floatingToggleButton.SetActive(!isExpanded);
        }
    }

    /// <summary>
    /// Static method to toggle log visibility.
    /// </summary>
    public static void Toggle()
    {
        if (instance != null)
        {
            instance.ToggleExpanded();
        }
    }

    /// <summary>
    /// Add an entry to the game log. Call from anywhere.
    /// </summary>
    public static void Log(string message)
    {
        if (instance == null) return;
        instance.AddEntry(message);
    }

    /// <summary>
    /// Add a turn-stamped entry (prefixes with turn number + side).
    /// </summary>
    public static void LogMove(int turnNumber, int color, string message)
    {
        if (instance == null) return;

        int displayTurn = (turnNumber / 2) + 1; // Chess-style turn numbering
        string prefix = displayTurn + ". " + (color == ChessConstants.BLACK ? "..." : "");
        string colorTag = color == ChessConstants.WHITE ? "<color=#FFDDA0>" : "<color=#D6BCFF>";
        instance.AddEntry(colorTag + prefix + message + "</color>");
    }

    /// <summary>
    /// Log a piece moving to a square.
    /// </summary>
    public static void LogPieceMove(int turnNumber, int color, PieceMove piece, int toX, int toY)
    {
        string pName = ShortPieceName(piece.piece);
        string square = SquareName(toX, toY);
        LogMove(turnNumber, color, pName + " " + square);
    }

    /// <summary>
    /// Log a piece capturing another piece.
    /// </summary>
    public static void LogCapture(int turnNumber, int color, PieceMove attacker, PieceMove victim, int toX, int toY)
    {
        string aName = ShortPieceName(attacker.piece);
        string vName = ShortPieceName(victim.piece);
        string square = SquareName(toX, toY);
        LogMove(turnNumber, color, aName + " x " + vName + " " + square);
    }

    /// <summary>
    /// Log an ability use.
    /// </summary>
    public static void LogAbility(int turnNumber, int color, PieceMove piece, int toX, int toY)
    {
        string pName = ShortPieceName(piece.piece);
        string square = SquareName(toX, toY);
        LogMove(turnNumber, color, pName + " ability " + square);
    }

    /// <summary>
    /// Log a game event (check, checkmate, etc.) with no turn prefix.
    /// </summary>
    public static void LogEvent(string message)
    {
        if (instance == null) return;
        instance.AddEntry(message);
    }

    // ========== Formatting Helpers ==========

    public static string ShortPieceName(int pieceType)
    {
        switch (pieceType)
        {
            case ChessConstants.PAWN:   return "Pawn";
            case ChessConstants.ROOK:   return "Rook";
            case ChessConstants.KNIGHT: return "Knight";
            case ChessConstants.BISHOP: return "Bishop";
            case ChessConstants.QUEEN:  return "Queen";
            case ChessConstants.KING:   return "King";
            default: return "?";
        }
    }

    public static string SquareName(int x, int y)
    {
        // White sits at rows 6-7 with column 7 on its left, so its first pawn move reads E4 as in any chess book
        return "" + (char)('A' + 7 - x) + (8 - y);
    }

    private void AddEntry(string message)
    {
        entries.Add(message);
        RefreshText();
        needsScroll = true;
    }

    private void RefreshText()
    {
        if (logText == null) return;

        // Keep last 200 entries to avoid unbounded growth
        if (entries.Count > 200)
        {
            entries.RemoveRange(0, entries.Count - 200);
        }

        logText.text = string.Join("\n", entries.ToArray());
    }

    // ========== UI Creation ==========

    private void CreateUI()
    {
        bool tall = UIKit.Portrait;
        RectTransform p = tall ? UIKit.Rect(UIKit.HudRoot, "GameLogPanel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 150), new Vector2(-56, 420))
            : UIKit.Pin(UIKit.HudRoot, "GameLogPanel", new Vector2(1, 0), new Vector2(-28, 28), new Vector2(430, 330));
        UIKit.Panel(p, UIKit.PlainEdge); panelObj = p.gameObject;
        UIKit.Column(p, 6, 20);
        RectTransform top = UIKit.Item(p, "Top", 44); UIKit.Row(top, 8);
        UIKit.Size(UIKit.Label(top, "Heading", "Match log", 29, UIKit.Gold, TextAnchor.MiddleLeft, false, true), -1, -1, 1);
        UIKit.Size(UIKit.Button(top, "ToggleButton", "Hide", ButtonStyle.Plain, ToggleExpanded, 0, 23, 44), 44, 96);
        RectTransform area = UIKit.Item(p, "Entries"); LayoutElement le = area.GetComponent<LayoutElement>(); le.flexibleHeight = 1;
        RectTransform c = UIKit.Scroll(area, 0, 0, out scrollRect);
        logText = UIKit.Label(c, "LogText", "", 25, UIKit.Ink, TextAnchor.UpperLeft); logText.lineSpacing = 1.05f;

        Button b = UIKit.Button(UIKit.HudRoot, "FloatingLogToggle", "Log", ButtonStyle.Plain, ToggleExpanded, 0, 28, 62);
        RectTransform r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0); r.anchoredPosition = new Vector2(-28, 28); r.sizeDelta = new Vector2(130, 62);
        floatingToggleButton = b.gameObject; floatingToggleButton.SetActive(false);
    }
}
