using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel for the selected piece: its element, both abilities, and the Cast button with its recharge state. Works by mouse and touch.
/// </summary>
public class SelectedPieceUI : MonoBehaviour, IHudPart
{
    private GameMaster gm;
    private RectTransform panel;
    private Image icon, edge;
    private Text title, passive, active;
    private Button cast;
    private Text castLabel;
    private PieceMove shown;
    private int shownType;

    void Start()
    {
        gm = GetComponent<GameMaster>(); BuildHud();
    }

    public void BuildHud()
    {
        shown = null;
        bool tall = UIKit.Portrait;
        panel = tall ? UIKit.Rect(UIKit.HudRoot, "SelectedPiece", Vector2.zero, new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 150), new Vector2(-56, 100))
            : UIKit.Pin(UIKit.HudRoot, "SelectedPiece", new Vector2(1, 1), new Vector2(-28, -28), new Vector2(430, 100));
        UIKit.Panel(panel, UIKit.PlainEdge); edge = panel.Find("Edge").GetComponent<Image>();
        UIKit.Column(panel, 12, 24); UIKit.FitHeight(panel);
        RectTransform top = UIKit.Item(panel, "Top", 46); UIKit.Row(top, 14);
        icon = UIKit.Icon(top, null, 42, Color.white); title = UIKit.Label(top, "Title", "", 34, UIKit.Gold, TextAnchor.MiddleLeft, false, true); UIKit.Size(title, -1, -1, 1);
        passive = UIKit.Label(panel, "Passive", "", 25, UIKit.Ink); active = UIKit.Label(panel, "Active", "", 25, UIKit.Ink);
        cast = UIKit.Button(panel, "CastButton", "Cast", ButtonStyle.Primary, () => gm.HandleAbilityActivation(), 0, 30, tall ? 84 : 62); castLabel = UIKit.LabelOf(cast);
        panel.gameObject.SetActive(false);
    }

    void Update()
    {
        PieceMove p = gm != null && gm.isPieceSelected && !gm.IsGameOver ? gm.selectedPiece : null;
        bool show = p != null && p.elementalPiece != null;
        if (panel.gameObject.activeSelf != show)
        {
            panel.gameObject.SetActive(show);
            if (show && UIKit.Portrait) GameLogUI.Collapse(); // both live at the bottom of a tall screen
        }
        if (!show) { shown = null; return; }

        ElementalPiece e = p.elementalPiece;
        if (p != shown || p.piece != shownType)
        {
            shown = p; shownType = p.piece;
            Color c = ElementalStyle.UIColor(e.elementId); string h = UIKit.Hex(c);
            icon.sprite = UIKit.ElementIcon(e.elementId); icon.enabled = icon.sprite != null; icon.color = c; edge.color = c;
            title.text = AbilityInfo.GetElementName(e.elementId) + " " + PieceIndexHelper.GetPieceTypeName(p.piece);
            passive.text = "<color=#" + h + ">" + AbilityInfo.GetPassiveName(e.elementId, p.piece) + "</color>\n" + AbilityInfo.GetPassiveDescription(e.elementId, p.piece);
            active.text = "<color=#" + h + ">" + AbilityInfo.GetActiveName(e.elementId, p.piece) + "</color>\n" + AbilityInfo.GetActiveDescription(e.elementId, p.piece);
        }
        string key = PlatformDetector.IsMobile ? "" : "  (Q)", label; bool on;
        if (gm.abilityExecutor != null && gm.abilityExecutor.isInAbilityMode) { label = "Cancel" + key; on = true; }
        else if (e.active == null || e.cooldown == null) { label = "No ability"; on = false; }
        else if (!e.cooldown.IsReady) { label = "Ready in " + e.cooldown.CurrentCooldown + (e.cooldown.CurrentCooldown == 1 ? " turn" : " turns"); on = false; }
        else if (gm.boardState.IsKingInCheck(p.color)) { label = "Not while in check"; on = false; }
        else { on = e.active.CanActivate(p, gm.boardState, gm.squareEffectManager); label = on ? "Cast" + key : "No target"; }
        if (castLabel.text != label) castLabel.text = label;
        if (cast.interactable != on) cast.interactable = on;
    }
}
