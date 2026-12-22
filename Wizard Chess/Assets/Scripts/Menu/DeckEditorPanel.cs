using UnityEngine;
using UnityEngine.UI;

/// <summary>Edit one saved deck: give each of the 16 pieces one of the five elements.</summary>
public class DeckEditorPanel : MonoBehaviour
{
    // Grid position to piece index in DeckSlot.elements: back rank, then pawns
    private static readonly int[] Order = { 8, 10, 12, 14, 15, 13, 11, 9, 0, 1, 2, 3, 4, 5, 6, 7 };

    private MainMenuUI menuUI;
    private DeckSaveData deckData;
    private int slotIndex, selected;
    private DeckSlot deck;
    private bool dirty;
    private GameObject page;
    private InputField nameInput;
    private Text slotText, info, status;
    private readonly Button[] cells = new Button[16], elements = new Button[5];
    private readonly Image[] pieceIcons = new Image[16], elementIcons = new Image[16];

    public void Init(MainMenuUI menu) { menuUI = menu; }

    public void Open(int slot, DeckSaveData data) { deckData = data; Build(); Load(Mathf.Clamp(slot, 0, 8)); }

    private void Load(int slot)
    {
        slotIndex = slot; deck = deckData.slots[slot].Clone(); deck.MigrateNoneToFire(); selected = 15;
        nameInput.SetTextWithoutNotify(deck.name); dirty = false;
        status.text = deckData.slots[slot].isEmpty ? "New deck" : "";
        Refresh();
    }

    private void Build()
    {
        if (page != null) Destroy(page);
        bool tall = UIKit.Portrait;
        RectTransform c = MainMenuUI.Page(transform, "Manage decks", () => menuUI.ReturnFromDeckEditor()); page = UIKit.PageRoot(c);
        UIKit.Column(c, tall ? 26 : 18);

        RectTransform top = UIKit.Item(c, "Top", 66); UIKit.Row(top, 14);
        UIKit.Size(UIKit.Button(top, "PrevSlot", "<", ButtonStyle.Plain, () => Navigate(-1)), 66, 72);
        slotText = UIKit.Label(top, "Slot", "", 30, UIKit.Ink, TextAnchor.MiddleCenter, true); UIKit.Size(slotText, -1, tall ? 110 : 170);
        UIKit.Size(UIKit.Button(top, "NextSlot", ">", ButtonStyle.Plain, () => Navigate(1)), 66, 72);
        nameInput = UIKit.Input(top, "DeckName", "Name this deck", 30); UIKit.Size(nameInput, 66, -1, 1); nameInput.onValueChanged.AddListener(_ => Touch());
        UIKit.Size(UIKit.Button(top, "SaveButton", "Save", ButtonStyle.Primary, Save), 66, tall ? 130 : 200);
        status = UIKit.Label(c, "Status", "", 26, UIKit.Muted, TextAnchor.MiddleRight); UIKit.Size(status, 30);

        RectTransform g = UIKit.Item(c, "Pieces"); GridLayoutGroup grid = g.gameObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = tall ? 4 : 8; grid.spacing = new Vector2(12, 12); grid.cellSize = tall ? new Vector2(214, 170) : UIKit.Compact ? new Vector2(158, 146) : new Vector2(196, 176); grid.childAlignment = TextAnchor.UpperCenter;
        for (int i = 0; i < 16; i++)
        {
            int piece = Order[i]; RectTransform t = UIKit.Item(g, "Piece_" + piece); t.gameObject.AddComponent<Image>(); UIKit.Tile(t);
            cells[i] = t.gameObject.AddComponent<Button>(); cells[i].targetGraphic = t.GetComponent<Image>(); UIKit.Tint(cells[i]); cells[i].onClick.AddListener(() => { selected = piece; Refresh(); });
            UIKit.Column(t, 2, 10, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            pieceIcons[i] = UIKit.Icon(t, UIKit.PieceIcon(PieceIndexHelper.GetPieceType(piece)), UIKit.Compact ? 76 : 96, Color.white);
            UIKit.Label(t, "Name", PieceIndexHelper.GetPieceLabel(piece), 25, UIKit.Ink, TextAnchor.MiddleCenter);
            Image e = UIKit.Icon(t, null, 40, Color.white); e.GetComponent<LayoutElement>().ignoreLayout = true; elementIcons[i] = e;
            RectTransform er = (RectTransform)e.transform; er.anchorMin = er.anchorMax = er.pivot = Vector2.one; er.anchoredPosition = new Vector2(-10, -10); er.sizeDelta = new Vector2(40, 40);
        }

        RectTransform pick = UIKit.Item(c, "Elements", 76); UIKit.Row(pick, 12).childForceExpandWidth = true;
        for (int i = 0; i < 5; i++)
        {
            int e = i + 1; elements[i] = UIKit.Button(pick, "Element_" + e, tall ? "" : AbilityInfo.GetElementName(e), ButtonStyle.Plain, () => { deck.elements[selected] = e; Touch(); Refresh(); }, e, 30, 76);
            UIKit.Size(elements[i], 76, -1, 1); if (tall) UIKit.LabelOf(elements[i]).gameObject.SetActive(false);
        }
        info = UIKit.Label(c, "Info", "", 27, UIKit.Ink, TextAnchor.UpperLeft); UIKit.Size(info, tall ? 190 : 104);

        RectTransform all = UIKit.Item(c, "All", 66); UIKit.Row(all, 14);
        UIKit.Size(UIKit.Button(all, "ApplyAll", "Use this element for every piece", ButtonStyle.Plain, ApplyAll, 0, 28), 66, -1, 1);
        UIKit.Size(UIKit.Button(all, "Examine", "Full details", ButtonStyle.Plain, () => menuUI.ShowPieceExamineFromEditor(deck.elements[selected], PieceIndexHelper.GetPieceType(selected)), 0, 28), 66, 260);
    }

    private void Refresh()
    {
        slotText.text = (slotIndex + 1) + " of 9";
        for (int i = 0; i < 16; i++)
        {
            int e = deck.elements[Order[i]]; Color c = ElementalStyle.UIColor(e);
            pieceIcons[i].color = Color.Lerp(Color.white, c, .72f); elementIcons[i].sprite = UIKit.ElementIcon(e); elementIcons[i].enabled = true; elementIcons[i].color = c;
            UIKit.Mark(cells[i], Order[i] == selected, c);
        }
        int cur = deck.elements[selected], type = PieceIndexHelper.GetPieceType(selected);
        for (int i = 0; i < 5; i++) UIKit.Mark(elements[i], i + 1 == cur, ElementalStyle.UIColor(i + 1));
        string h = UIKit.Hex(ElementalStyle.UIColor(cur));
        info.text = "<color=#" + h + ">" + AbilityInfo.GetPassiveName(cur, type) + "</color>  " + AbilityInfo.GetPassiveDescription(cur, type)
            + "\n<color=#" + h + ">" + AbilityInfo.GetActiveName(cur, type) + "</color>  " + AbilityInfo.GetActiveDescription(cur, type);
    }

    private void Touch() { dirty = true; status.text = "Not saved yet"; status.color = UIKit.Gold; }

    private void ApplyAll()
    {
        int e = deck.elements[selected];
        for (int i = 0; i < 16; i++) deck.elements[i] = e;
        Touch(); Refresh();
    }

    private void Navigate(int step)
    {
        if (dirty) Save(); // moving on must not throw away edits
        Load((slotIndex + step + 9) % 9);
    }

    private void Save()
    {
        deck.name = string.IsNullOrEmpty(nameInput.text.Trim()) ? "Deck " + (slotIndex + 1) : nameInput.text.Trim();
        nameInput.SetTextWithoutNotify(deck.name); deck.isEmpty = false;
        deckData.slots[slotIndex] = deck.Clone(); DeckPersistence.Save(deckData); menuUI.ReloadDeckData();
        dirty = false; status.text = "Saved " + deck.name; status.color = UIKit.Good;
    }
}
