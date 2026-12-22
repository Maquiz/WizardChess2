using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// In-game pause menu with Resign, Offer a Draw, Exit to Main Menu, and Resume.
/// Accessible via Escape key (desktop), on-screen button, or back gesture (mobile).
/// Blocks board input while open. Attached to GameMaster object.
/// </summary>
public class InGameMenuUI : MonoBehaviour, IHudPart
{
    public bool IsMenuOpen { get; private set; }
    private bool isConfirmOpen;
    private bool isDrawOfferPending;
    private bool isDrawOfferReceived;

    private GameMaster gm;
    private Canvas canvas;
    private IInputService inputService;

    // UI elements
    private GameObject menuButton;
    private GameObject menuOverlay;
    private GameObject confirmOverlay;
    private GameObject drawOfferOverlay;
    private Button drawButton, resumeButton;
    private Text drawButtonText;
    private SettingsUI settingsUI;

    void Start()
    {
        gm = GetComponent<GameMaster>();

        // Subscribe to input service menu toggle
        inputService = InputServiceLocator.Current;
        if (inputService != null)
        {
            inputService.OnMenuToggle += OnMenuToggleRequested;
        }

        BuildHud();
    }

    public void BuildHud()
    {
        canvas = UIKit.Hud;
        CreateMenuButton();
        CreateMenuOverlay();
        CreateConfirmDialog();
        CreateDrawOfferPopup();
        if (isDrawOfferReceived) drawOfferOverlay.SetActive(true);
        if (settingsUI == null) settingsUI = gameObject.AddComponent<SettingsUI>();
        settingsUI.Init(canvas, OnSettingsClose);
    }

    void OnDestroy()
    {
        // Unsubscribe from input events
        if (inputService != null)
        {
            inputService.OnMenuToggle -= OnMenuToggleRequested;
        }
    }

    void Update()
    {
        if (gm == null) return;

        bool isGameOver = gm.currentGameState == GameState.WhiteWins
                       || gm.currentGameState == GameState.BlackWins
                       || gm.currentGameState == GameState.Stalemate
                       || gm.currentGameState == GameState.Draw;

        // Auto-close everything when game ends
        if (isGameOver)
        {
            if (settingsUI != null && settingsUI.IsVisible) settingsUI.Hide();
            if (IsMenuOpen) CloseMenu();
            if (isConfirmOpen) CloseConfirmDialog();
            if (isDrawOfferReceived) CloseDrawOfferPopup();
            if (menuButton != null) menuButton.SetActive(false);
            return;
        }

        // Hide button during draft or before setup complete
        if (menuButton != null)
        {
            menuButton.SetActive(gm.isSetupComplete && !gm.isDraftPhase);
        }

        // Note: Menu toggle is handled via OnMenuToggleRequested from input service
    }

    /// <summary>
    /// Handle menu toggle request from input service (Escape key or mobile back button).
    /// </summary>
    private void OnMenuToggleRequested()
    {
        if (gm == null) return;

        bool isGameOver = gm.currentGameState == GameState.WhiteWins
                       || gm.currentGameState == GameState.BlackWins
                       || gm.currentGameState == GameState.Stalemate
                       || gm.currentGameState == GameState.Draw;
        if (isGameOver) return;

        // If draw offer popup is showing, ignore toggle (must accept/decline)
        if (isDrawOfferReceived) return;

        // If settings panel is open, close it and return to menu
        if (settingsUI != null && settingsUI.IsVisible)
        {
            settingsUI.Hide();
            return;
        }

        if (isConfirmOpen)
        {
            // Close confirm dialog only
            CloseConfirmDialog();
        }
        else if (IsMenuOpen)
        {
            CloseMenu();
        }
        else
        {
            // Only open during playable states
            if (gm.currentGameState == GameState.Playing
                || gm.currentGameState == GameState.WhiteInCheck
                || gm.currentGameState == GameState.BlackInCheck)
            {
                OpenMenu();
            }
        }
    }

    // ========== Menu Button (bottom-right) ==========

    private void CreateMenuButton()
    {
        Button b = UIKit.Button(UIKit.HudRoot, "PauseMenuButton", "Pause", ButtonStyle.Plain, OpenMenu, 0, 28, 62);
        RectTransform r = (RectTransform)b.transform;
        r.anchorMin = r.anchorMax = r.pivot = UIKit.Portrait ? Vector2.one : new Vector2(0, 0);
        r.anchoredPosition = UIKit.Portrait ? new Vector2(-28, -28) : new Vector2(28, 28); r.sizeDelta = new Vector2(150, 62);
        menuButton = b.gameObject; menuButton.SetActive(false);
    }

    private void CreateMenuOverlay()
    {
        RectTransform p = UIKit.Dialog(UIKit.HudRoot, "InGameMenuOverlay", "Paused", 560, UIKit.PlainEdge); menuOverlay = p.parent.gameObject;
        resumeButton = UIKit.Button(p, "ResumeButton", "Resume", ButtonStyle.Primary, CloseMenu);
        UIKit.Button(p, "SettingsButton", "Settings", ButtonStyle.Plain, OnSettingsClicked);
        drawButton = UIKit.Button(p, "DrawButton", "Offer a draw", ButtonStyle.Plain, OnDrawClicked); drawButtonText = UIKit.LabelOf(drawButton);
        UIKit.Button(p, "ResignButton", "Resign", ButtonStyle.Danger, OnResignClicked);
        UIKit.Button(p, "ExitButton", "Leave to main menu", ButtonStyle.Plain, OnExitClicked);
        menuOverlay.SetActive(false);
    }

    private void CreateConfirmDialog()
    {
        RectTransform p = UIKit.Dialog(UIKit.HudRoot, "ResignConfirmOverlay", "Resign?", 640, UIKit.DangerEdge); confirmOverlay = p.parent.gameObject;
        UIKit.Label(p, "ConfirmText", "Your opponent wins this match.", 30, UIKit.Ink, TextAnchor.MiddleCenter);
        Pair(p, "Resign", ButtonStyle.Danger, OnConfirmResign, "Keep playing", ButtonStyle.Plain, CloseConfirmDialog);
        confirmOverlay.SetActive(false);
    }

    private void CreateDrawOfferPopup()
    {
        RectTransform p = UIKit.Dialog(UIKit.HudRoot, "DrawOfferOverlay", "Draw?", 640, UIKit.IceEdge); drawOfferOverlay = p.parent.gameObject;
        UIKit.Label(p, "DrawOfferText", "Your opponent offers a draw.", 30, UIKit.Ink, TextAnchor.MiddleCenter);
        Pair(p, "Accept draw", ButtonStyle.Cool, OnAcceptDraw, "Decline", ButtonStyle.Plain, OnDeclineDraw);
        drawOfferOverlay.SetActive(false);
    }

    private static void Pair(Transform p, string a, ButtonStyle sa, UnityEngine.Events.UnityAction fa, string b, ButtonStyle sb, UnityEngine.Events.UnityAction fb)
    {
        RectTransform row = UIKit.Item(p, "Buttons", 70); UIKit.Row(row, 16).childForceExpandWidth = true;
        UIKit.Size(UIKit.Button(row, a, a, sa, fa, 0, 30, 70), 70, -1, 1); UIKit.Size(UIKit.Button(row, b, b, sb, fb, 0, 30, 70), 70, -1, 1);
    }

    // ========== Open / Close ==========

    public void OpenMenu()
    {
        // Exit ability mode and deselect piece if needed
        if (gm.abilityExecutor != null && gm.abilityExecutor.isInAbilityMode)
        {
            gm.abilityExecutor.ExitAbilityMode();
        }
        if (gm.isPieceSelected && gm.selectedPiece != null)
        {
            gm.selectedPiece.hideMovesHelper();
            gm.deSelectPiece();
        }

        IsMenuOpen = true;
        menuOverlay.transform.SetAsLastSibling();
        menuOverlay.SetActive(true);
        UIKit.Focus(resumeButton);

        // Update draw button state
        if (drawButton != null && drawButtonText != null)
        {
            if (isDrawOfferPending)
            {
                drawButtonText.text = "Draw offered";
                drawButton.interactable = false;
            }
            else
            {
                drawButtonText.text = "Offer a draw";
                drawButton.interactable = true;
            }
        }
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        if (menuOverlay != null) menuOverlay.SetActive(false);
        if (isConfirmOpen) CloseConfirmDialog();
    }

    private void CloseConfirmDialog()
    {
        isConfirmOpen = false;
        if (confirmOverlay != null) confirmOverlay.SetActive(false);
    }

    private void CloseDrawOfferPopup()
    {
        isDrawOfferReceived = false;
        if (drawOfferOverlay != null) drawOfferOverlay.SetActive(false);
    }

    // ========== Button Handlers ==========

    private void OnSettingsClicked()
    {
        if (settingsUI != null) settingsUI.Show();
    }

    private void OnSettingsClose()
    {
        // Settings closed via Back button — menu stays open underneath
    }

    private void OnResignClicked()
    {
        isConfirmOpen = true;
        confirmOverlay.transform.SetAsLastSibling();
        confirmOverlay.SetActive(true);
    }

    private void OnConfirmResign()
    {
        CloseConfirmDialog();
        CloseMenu();
        gm.endedByResignation = true;

        if (gm.networkController != null)
        {
            // Online: local player loses
            int loserColor = gm.networkController.LocalColor;
            if (loserColor == ChessConstants.WHITE)
                gm.currentGameState = GameState.BlackWins;
            else
                gm.currentGameState = GameState.WhiteWins;

            gm.networkController.SendResign();
        }
        else
        {
            // Local: the player to move gives up. Against the AI it is always the human, even during the AI's turn.
            int loser = MatchConfig.isAIMatch ? (MatchConfig.aiColor == ChessConstants.WHITE ? ChessConstants.BLACK : ChessConstants.WHITE) : gm.currentMove;
            if (loser == ChessConstants.WHITE)
                gm.currentGameState = GameState.BlackWins;
            else
                gm.currentGameState = GameState.WhiteWins;
        }

        string winner = gm.currentGameState == GameState.WhiteWins ? "White" : "Black";
        GameLogUI.LogEvent("<color=#FF8F80>Resignation. " + winner + " wins.</color>");
    }

    private void OnDrawClicked()
    {
        if (gm.networkController != null)
        {
            // Online: send draw offer
            isDrawOfferPending = true;
            gm.networkController.SendDrawOffer();
            CloseMenu();
            GameLogUI.LogEvent("<color=#FFE9B8>Draw offered to opponent.</color>");
        }
        else
        {
            // Local/AI: draw immediately
            CloseMenu();
            gm.currentGameState = GameState.Draw;
            GameLogUI.LogEvent("<color=#FFE9B8>Draw agreed.</color>");
        }
    }

    private void OnExitClicked()
    {
        CloseMenu();
        if (PhotonConnectionManager.Instance != null)
        {
            PhotonConnectionManager.Instance.Disconnect();
        }
        MatchConfig.Clear();
        SceneManager.LoadScene("MainMenu");
    }

    // ========== Public Methods (called by NetworkGameController RPCs) ==========

    /// <summary>
    /// Show draw offer popup to receiving player.
    /// </summary>
    public void ShowDrawOffer()
    {
        // Close pause menu first if it's open
        if (IsMenuOpen) CloseMenu();

        isDrawOfferReceived = true;
        drawOfferOverlay.transform.SetAsLastSibling();
        drawOfferOverlay.SetActive(true);
    }

    private void OnAcceptDraw()
    {
        CloseDrawOfferPopup();
        gm.currentGameState = GameState.Draw;
        GameLogUI.LogEvent("<color=#FFE9B8>Draw accepted.</color>");

        if (gm.networkController != null)
        {
            gm.networkController.SendDrawResponse(true);
        }
    }

    private void OnDeclineDraw()
    {
        CloseDrawOfferPopup();
        GameLogUI.LogEvent("<color=#FFE9B8>Draw declined.</color>");

        if (gm.networkController != null)
        {
            gm.networkController.SendDrawResponse(false);
        }
    }

    /// <summary>
    /// Handle opponent's response to our draw offer.
    /// </summary>
    public void OnDrawResponseReceived(bool accepted)
    {
        isDrawOfferPending = false;

        if (accepted)
        {
            gm.currentGameState = GameState.Draw;
            GameLogUI.LogEvent("<color=#FFE9B8>Draw accepted by opponent.</color>");
        }
        else
        {
            GameLogUI.LogEvent("<color=#FFE9B8>Draw declined by opponent.</color>");
        }
    }

    /// <summary>
    /// Handle opponent resignation. Sets game state to local player's win.
    /// </summary>
    public void OnOpponentResigned()
    {
        // Close all popups
        if (IsMenuOpen) CloseMenu();
        if (isConfirmOpen) CloseConfirmDialog();
        if (isDrawOfferReceived) CloseDrawOfferPopup();

        if (gm.networkController != null)
        {
            gm.endedByResignation = true;
            int localColor = gm.networkController.LocalColor;
            if (localColor == ChessConstants.WHITE)
                gm.currentGameState = GameState.WhiteWins;
            else
                gm.currentGameState = GameState.BlackWins;
        }

        GameLogUI.LogEvent("<color=#FF8F80>Opponent resigned. You win!</color>");
    }
}
