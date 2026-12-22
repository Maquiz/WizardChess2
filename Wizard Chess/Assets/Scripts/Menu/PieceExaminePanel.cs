using UnityEngine;
using UnityEngine.UI;

/// <summary>Reference for every ability by element and piece, plus a glossary of square and status effects.</summary>
public class PieceExaminePanel : MonoBehaviour
{
    private static readonly int[] Types = { ChessConstants.PAWN, ChessConstants.ROOK, ChessConstants.KNIGHT, ChessConstants.BISHOP, ChessConstants.QUEEN, ChessConstants.KING };

    private MainMenuUI menuUI;
    private bool returnToEditor, showEffects;
    private int element = 1, type = 1;
    private GameObject page, cards, effects, typeRow;
    private readonly Button[] tabs = new Button[6], types = new Button[6];
    private Text passiveName, passiveText, activeName, activeText, cooldown;

    public void Init(MainMenuUI menu) { menuUI = menu; }
    public void SetReturnToEditor(bool value) { returnToEditor = value; }

    public void Open(int preselectedElement = -1, int preselectedPiece = -1)
    {
        element = preselectedElement >= 1 && preselectedElement <= 5 ? preselectedElement : 1;
        type = preselectedPiece >= 1 && preselectedPiece <= 6 ? preselectedPiece : 1;
        showEffects = false; Build(); Refresh();
    }

    private void Build()
    {
        if (page != null) Destroy(page);
        bool tall = UIKit.Portrait;
        RectTransform c = MainMenuUI.Page(transform, "Examine pieces", Back); page = c.parent.gameObject;
        UIKit.Column(c, 18);
        RectTransform a = UIKit.Item(c, "Tabs", 72); UIKit.Row(a, 12).childForceExpandWidth = true;
        for (int i = 0; i < 6; i++)
        {
            int e = i + 1; string n = e == 6 ? "Effects" : tall ? "" : AbilityInfo.GetElementName(e);
            tabs[i] = UIKit.Button(a, "Tab_" + e, n, ButtonStyle.Plain, () => { showEffects = e == 6; if (e < 6) element = e; Refresh(); }, e == 6 ? 0 : e, tall ? 26 : 29, 72); UIKit.Size(tabs[i], 72, -1, 1);
            if (n == "") UIKit.LabelOf(tabs[i]).gameObject.SetActive(false);
        }
        RectTransform b = UIKit.Item(c, "Types", 128); typeRow = b.gameObject; UIKit.Row(b, 12).childForceExpandWidth = true;
        for (int i = 0; i < 6; i++)
        {
            int t = Types[i]; RectTransform r = UIKit.Item(b, "Type_" + t, 128, -1, 1); r.gameObject.AddComponent<Image>(); UIKit.Tile(r);
            types[i] = r.gameObject.AddComponent<Button>(); types[i].targetGraphic = r.GetComponent<Image>(); UIKit.Tint(types[i]); types[i].onClick.AddListener(() => { type = t; Refresh(); });
            UIKit.Column(r, 0, 8, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            UIKit.Icon(r, UIKit.PieceIcon(t), 72, Color.white); UIKit.Label(r, "Name", PieceIndexHelper.GetPieceTypeName(t), 25, UIKit.Ink, TextAnchor.MiddleCenter);
        }
        RectTransform k = UIKit.Item(c, "Cards"); cards = k.gameObject;
        if (tall) UIKit.Column(k, 18); else UIKit.Row(k, 18, 0, TextAnchor.UpperLeft).childForceExpandWidth = true;
        Card(k, "Passive. Always on.", out passiveName, out passiveText); Text foot; foot = Card(k, "Active. Takes your turn.", out activeName, out activeText); cooldown = foot;
        RectTransform g = UIKit.Item(c, "Effects"); effects = g.gameObject; LayoutElement le = g.GetComponent<LayoutElement>(); le.flexibleHeight = 1; le.minHeight = 300; UIKit.Panel(g, UIKit.PlainEdge);
        ScrollRect sr; RectTransform list = UIKit.Scroll(g, 16, 30, out sr);
        UIKit.Label(list, "H", "On squares", 34, UIKit.Gold, TextAnchor.MiddleLeft, true);
        foreach (SquareEffectType s in new[] { SquareEffectType.Fire, SquareEffectType.StoneWall, SquareEffectType.LightningField, SquareEffectType.Ice, SquareEffectType.ShadowVeil, SquareEffectType.ShadowDecoy })
            UIKit.Label(list, "E", "<color=#" + AbilityInfo.GetSquareEffectColor(s) + ">" + AbilityInfo.GetSquareEffectName(s) + "</color>  " + AbilityInfo.GetSquareEffectDescription(s), 27, UIKit.Ink);
        UIKit.Label(list, "H", "On pieces", 34, UIKit.Gold, TextAnchor.MiddleLeft, true);
        foreach (StatusEffectType s in new[] { StatusEffectType.Stunned, StatusEffectType.Singed, StatusEffectType.Frozen, StatusEffectType.Chilled, StatusEffectType.Veiled, StatusEffectType.Marked })
            UIKit.Label(list, "E", "<color=#" + AbilityInfo.GetStatusEffectColor(s) + ">" + AbilityInfo.GetStatusEffectName(s) + "</color>  " + AbilityInfo.GetStatusEffectDescription(s), 27, UIKit.Ink);
        UIKit.Focus(tabs[element - 1]);
    }

    private static Text Card(Transform parent, string kind, out Text name, out Text text)
    {
        RectTransform r = UIKit.Item(parent, "Card", UIKit.Portrait ? 300 : 340, -1, 1); UIKit.Panel(r, UIKit.PlainEdge); UIKit.Column(r, 10, 34);
        UIKit.Label(r, "Kind", kind, 26, UIKit.Muted); name = UIKit.Label(r, "Name", "", 40, UIKit.Ink, TextAnchor.MiddleLeft, true); text = UIKit.Label(r, "Text", "", 30, UIKit.Ink);
        return UIKit.Label(r, "Foot", "", 27, UIKit.Gold);
    }

    private void Refresh()
    {
        for (int i = 0; i < 6; i++) UIKit.Mark(tabs[i], i == 5 ? showEffects : !showEffects && i + 1 == element, i == 5 ? UIKit.Gold : ElementalStyle.UIColor(i + 1));
        cards.SetActive(!showEffects); typeRow.SetActive(!showEffects); effects.SetActive(showEffects);
        Color c = ElementalStyle.UIColor(element);
        for (int i = 0; i < 6; i++) { UIKit.Mark(types[i], Types[i] == type, c); types[i].transform.Find("Icon").GetComponent<Image>().color = Color.Lerp(Color.white, c, .7f); }
        passiveName.text = AbilityInfo.GetPassiveName(element, type); passiveText.text = AbilityInfo.GetPassiveDescription(element, type); passiveName.color = activeName.color = c;
        activeName.text = AbilityInfo.GetActiveName(element, type); activeText.text = AbilityInfo.GetActiveDescription(element, type);
        int cd = AbilityFactory.GetCooldown(element, type); cooldown.text = "Recharges in " + cd + (cd == 1 ? " turn" : " turns");
    }

    private void Back()
    {
        if (returnToEditor) { returnToEditor = false; menuUI.ReturnToDeckEditor(); }
        else menuUI.ReturnFromPieceExamine();
    }
}
