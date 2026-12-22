using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI component that displays explanations for why moves are invalid.
/// Shows a tooltip when hovering over squares that the selected piece cannot move to.
/// </summary>
public class MoveExplanationUI : MonoBehaviour, IHudPart
{
    // UI References (created dynamically if not assigned)
    private GameObject tooltipPanel;
    private Text tooltipText;

    // Settings
    public float showDelay = 0.3f;          // Wait before showing tooltip

    // State
    private float hoverTimer;
    private (int x, int y) lastHoveredSquare = (-1, -1);
    private bool isShowingTooltip;
    private PieceMove trackedPiece;         // Piece we're tracking rejections for
    private GameMaster gm;
    private IInputService inputService;

    void Start()
    {
        gm = GetComponent<GameMaster>();
        if (gm == null)
        {
            gm = FindFirstObjectByType<GameMaster>();
        }
        inputService = InputServiceLocator.Current;

        BuildHud();
    }

    public void BuildHud() { CreateTooltipUI(); HideTooltip(); }

    void Update()
    {
        // Only show tooltips when a piece is selected
        if (gm == null || !gm.isPieceSelected || gm.selectedPiece == null || inputService == null)
        {
            HideTooltip();
            return;
        }

        // Track the currently selected piece
        if (trackedPiece != gm.selectedPiece)
        {
            trackedPiece = gm.selectedPiece;
            HideTooltip();
        }

        // Raycast to find hovered square
        Ray ray = Camera.main.ScreenPointToRay(inputService.PointerPosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            Square hoveredSquare = null;

            if (hit.collider.gameObject.tag == "Board")
            {
                hoveredSquare = hit.collider.gameObject.GetComponent<Square>();
            }
            else if (hit.collider.gameObject.tag == "Piece")
            {
                PieceMove p = hit.collider.gameObject.GetComponent<PieceMove>();
                if (p != null) hoveredSquare = p.curSquare;
            }

            if (hoveredSquare != null)
            {
                HandleSquareHover(hoveredSquare.x, hoveredSquare.y);
            }
            else
            {
                HideTooltip();
                lastHoveredSquare = (-1, -1);
            }
        }
        else
        {
            HideTooltip();
            lastHoveredSquare = (-1, -1);
        }

        // Update tooltip position to follow mouse
        if (isShowingTooltip && tooltipPanel != null)
        {
            UpdateTooltipPosition();
        }
    }

    private void HandleSquareHover(int x, int y)
    {
        // Check if this is a valid move (don't show tooltip for valid moves)
        // Use IsMoveValid() instead of checkMoves() to avoid side effect of showing move indicators
        if (trackedPiece != null && trackedPiece.IsMoveValid(x, y))
        {
            HideTooltip();
            lastHoveredSquare = (-1, -1);
            return;
        }

        // Check if we moved to a new square
        if (lastHoveredSquare.x != x || lastHoveredSquare.y != y)
        {
            lastHoveredSquare = (x, y);
            hoverTimer = 0f;
            HideTooltip();
        }

        // Accumulate hover time
        hoverTimer += Time.deltaTime;

        // Show tooltip after delay
        if (hoverTimer >= showDelay && !isShowingTooltip)
        {
            string explanation = MoveRejectionTracker.GetExplanation(x, y);
            if (!string.IsNullOrEmpty(explanation))
            {
                ShowTooltip(explanation);
            }
        }
    }

    private void ShowTooltip(string text)
    {
        if (tooltipPanel == null || tooltipText == null) return;

        tooltipText.text = text;
        tooltipPanel.SetActive(true);
        isShowingTooltip = true;

        // Force layout rebuild to get correct size
        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipPanel.GetComponent<RectTransform>());

        UpdateTooltipPosition();
    }

    public void HideTooltip()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.SetActive(false);
        }
        isShowingTooltip = false;
        hoverTimer = 0f;
    }

    private void UpdateTooltipPosition()
    {
        if (tooltipPanel == null || inputService == null) return;

        UIKit.PlaceNearPointer(tooltipPanel.GetComponent<RectTransform>(), inputService.PointerPosition);
    }

    private void CreateTooltipUI()
    {
        RectTransform r = UIKit.Rect(UIKit.Hud.transform, "MoveExplanation", Vector2.zero, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(400, 60));
        UIKit.Panel(r, UIKit.DangerEdge, .96f).raycastTarget = false; tooltipPanel = r.gameObject;
        UIKit.Column(r, 0, 16); UIKit.FitHeight(r);
        tooltipText = UIKit.Label(r, "TooltipText", "", 25, UIKit.Ink);
    }

    /// <summary>
    /// Force show a tooltip for a specific square (called externally).
    /// </summary>
    public void ShowExplanation(int x, int y)
    {
        string explanation = MoveRejectionTracker.GetExplanation(x, y);
        if (!string.IsNullOrEmpty(explanation))
        {
            ShowTooltip(explanation);
        }
    }
}
