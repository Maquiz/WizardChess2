using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mouse-over tooltip that shows piece name, element, and ability info.
/// Attach to the GameMaster GameObject. Creates its own UI elements at runtime.
/// </summary>
public class PieceTooltipUI : MonoBehaviour, IHudPart
{
    private GameMaster gm;
    private GameObject tooltipPanel;
    private Text tooltipText;
    private Image pieceIcon;
    private Canvas canvas;
    private PieceMove lastHoveredPiece;
    private int lastPieceType = -1;
    private RectTransform tooltipRect;

    // Input service for pointer position
    private IInputService inputService;

    // Pre-loaded piece icon sprites (index 0 unused, 1-6 = PAWN..KING)
    private Sprite[] pieceSprites;

    void Start()
    {
        gm = GetComponent<GameMaster>();
        inputService = InputServiceLocator.Current;
        LoadPieceSprites();
        BuildHud();
    }

    public void BuildHud() { canvas = UIKit.Hud; lastHoveredPiece = null; CreateTooltipUI(); }

    private void LoadPieceSprites()
    {
        pieceSprites = new Sprite[7];
        for (int i = ChessConstants.PAWN; i <= ChessConstants.KING; i++)
        {
            pieceSprites[i] = Resources.Load<Sprite>(PieceIndexHelper.GetIconResourcePath(i));
        }
    }

    private void CreateTooltipUI()
    {
        tooltipRect = UIKit.Rect(canvas.transform, "PieceTooltip", Vector2.zero, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(460, 100));
        UIKit.Panel(tooltipRect, UIKit.PlainEdge, .96f).raycastTarget = false; tooltipPanel = tooltipRect.gameObject;
        UIKit.Column(tooltipRect, 0, 20); UIKit.FitHeight(tooltipRect);
        tooltipText = UIKit.Label(tooltipRect, "TooltipText", "", 24, UIKit.Ink, TextAnchor.UpperLeft);
        pieceIcon = UIKit.Icon(tooltipRect, null, 48, Color.white); pieceIcon.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform r = (RectTransform)pieceIcon.transform; r.anchorMin = r.anchorMax = r.pivot = Vector2.one; r.anchoredPosition = new Vector2(-14, -12); r.sizeDelta = new Vector2(48, 48);
        tooltipPanel.SetActive(false);
    }

    void Update()
    {
        if (canvas == null || tooltipPanel == null || inputService == null) return;

        // Don't show tooltip during ability mode or draft phase
        if (gm != null && gm.isDraftPhase) { HideTooltip(); return; }

        // The selected piece already has its own panel, and nothing should cover the board while aiming an ability
        if (gm != null && (gm.IsGameOver || (gm.inGameMenuUI != null && gm.inGameMenuUI.IsMenuOpen) || (gm.abilityExecutor != null && gm.abilityExecutor.isInAbilityMode))) { HideTooltip(); return; }
        if (UIKit.PointerOverHud(inputService.PointerPosition)) { HideTooltip(); return; }

        Ray ray = Camera.main.ScreenPointToRay(inputService.PointerPosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.collider.gameObject.CompareTag("Piece"))
            {
                PieceMove pm = hit.collider.gameObject.GetComponent<PieceMove>();
                if (pm != null && !(gm != null && gm.isPieceSelected && gm.selectedPiece == pm))
                {
                    ShowTooltip(pm);
                    PositionTooltip();
                    return;
                }
            }
        }

        HideTooltip();
    }

    private void ShowTooltip(PieceMove pm)
    {
        if (lastHoveredPiece == pm && lastPieceType == pm.piece && tooltipPanel.activeSelf) return;
        lastHoveredPiece = pm;
        lastPieceType = pm.piece;

        // Update piece icon
        if (pieceIcon != null && pieceSprites != null)
        {
            int pt = pm.piece;
            if (pt >= ChessConstants.PAWN && pt <= ChessConstants.KING)
            {
                pieceIcon.sprite = pieceSprites[pt];
                pieceIcon.color = (pm.elementalPiece != null)
                    ? GetElementTextColor(pm.elementalPiece.elementId)
                    : Color.white;
                pieceIcon.enabled = true;
            }
            else
            {
                pieceIcon.enabled = false;
            }
        }

        string text = BuildTooltipText(pm);
        tooltipText.text = text;

        tooltipPanel.SetActive(true);
    }

    private void HideTooltip()
    {
        if (tooltipPanel != null && tooltipPanel.activeSelf)
        {
            tooltipPanel.SetActive(false);
            lastHoveredPiece = null;
            lastPieceType = -1;
        }
    }

    private string BuildTooltipText(PieceMove pm)
    {
        string pieceName = pm.printPieceName();
        string position = pm.printSquare(pm.curx, pm.cury);

        string text = "<size=30>" + pieceName + "</size>  " + position + "\n";

        if (pm.elementalPiece != null)
        {
            ElementalPiece ep = pm.elementalPiece;
            string elemName = AbilityInfo.GetElementName(ep.elementId);
            Color elemColor = GetElementTextColor(ep.elementId);
            string hexColor = ColorUtility.ToHtmlStringRGB(elemColor);
            text += "<color=#" + hexColor + ">" + elemName + "</color>\n\n";

            // Passive
            string passiveName = AbilityInfo.GetPassiveName(ep.elementId, pm.piece);
            string passiveDesc = AbilityInfo.GetPassiveDescription(ep.elementId, pm.piece);
            text += "Passive: " + passiveName + "\n";
            text += "<color=#CDBFE0>" + passiveDesc + "</color>\n\n";

            // Active
            string activeName = AbilityInfo.GetActiveName(ep.elementId, pm.piece);
            string activeDesc = AbilityInfo.GetActiveDescription(ep.elementId, pm.piece);
            string cdInfo = "";
            if (ep.cooldown != null)
            {
                if (ep.cooldown.IsReady)
                    cdInfo = "<color=#80EDA8>ready</color>";
                else
                    cdInfo = "<color=#FF8F80>ready in " + ep.cooldown.CurrentCooldown + "</color>";
            }
            text += "Active: " + activeName + "  " + cdInfo + "\n";
            text += "<color=#CDBFE0>" + activeDesc + "</color>";

            // Status effects with descriptions
            foreach (StatusEffectType s in System.Enum.GetValues(typeof(StatusEffectType)))
            {
                if (!ep.HasStatusEffect(s) || string.IsNullOrEmpty(AbilityInfo.GetStatusEffectDescription(s))) continue;
                text += "\n\n<color=#" + AbilityInfo.GetStatusEffectColor(s) + ">" + AbilityInfo.GetStatusEffectName(s) + "</color>";
                text += "\n<color=#CDBFE0>" + AbilityInfo.GetStatusEffectDescription(s) + "</color>";
            }
        }

        // Square effect on current square
        if (pm.curSquare != null && pm.curSquare.activeEffect != null)
        {
            SquareEffectType seType = pm.curSquare.activeEffect.effectType;
            if (seType != SquareEffectType.None)
            {
                string seColor = AbilityInfo.GetSquareEffectColor(seType);
                text += "\n\n<color=#" + seColor + ">Standing on: "
                    + AbilityInfo.GetSquareEffectName(seType) + "</color>";
                text += "\n<color=#CDBFE0>" + AbilityInfo.GetSquareEffectDescription(seType) + "</color>";
            }
        }

        return text;
    }

    private Color GetElementTextColor(int elementId) { return ElementalStyle.UIColor(elementId); }

    private void PositionTooltip()
    {
        UIKit.PlaceNearPointer(tooltipRect, inputService.PointerPosition);
    }
}
