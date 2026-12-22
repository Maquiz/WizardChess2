using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The nine saved decks as a grid of tiles. Shared by the local, AI and online match screens.</summary>
public class DeckGrid
{
    private readonly Button[] tiles = new Button[9];
    private readonly DeckSaveData data;

    public DeckGrid(Transform parent, DeckSaveData decks, Action<int> onPick, Action<int> onEmpty)
    {
        data = decks;
        RectTransform r = UIKit.Item(parent, "DeckGrid");
        GridLayoutGroup g = r.gameObject.AddComponent<GridLayoutGroup>();
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 3; g.spacing = new Vector2(16, 16);
        g.cellSize = UIKit.Portrait ? new Vector2(290, 150) : new Vector2(400, UIKit.Compact ? 92 : 112); g.childAlignment = TextAnchor.UpperCenter;
        for (int i = 0; i < 9; i++)
        {
            int slot = i; DeckSlot d = decks.slots[i];
            RectTransform t = UIKit.Item(r, "Deck_" + i); t.gameObject.AddComponent<Image>(); UIKit.Tile(t);
            Button b = t.gameObject.AddComponent<Button>(); b.targetGraphic = t.GetComponent<Image>(); UIKit.Tint(b); tiles[i] = b;
            b.onClick.AddListener(() => { if (data.slots[slot].isEmpty) onEmpty(slot); else onPick(slot); });
            UIKit.Column(t, UIKit.Compact ? 2 : 6, UIKit.Compact ? 8 : 14, TextAnchor.MiddleCenter);
            if (d.isEmpty) { UIKit.Label(t, "Name", "Empty slot " + (i + 1), 25, new Color(.8f, .75f, .88f, .55f), TextAnchor.MiddleCenter); continue; }
            Text name = UIKit.Label(t, "Name", Name(d, i), 28, UIKit.Ink, TextAnchor.MiddleCenter, true);
            name.horizontalOverflow = HorizontalWrapMode.Wrap; name.resizeTextForBestFit = true; name.resizeTextMaxSize = 28; name.resizeTextMinSize = 18; UIKit.Size(name, 34);
            RectTransform row = UIKit.Item(t, "Elements", 30); UIKit.Row(row, 6, 0, TextAnchor.MiddleCenter);
            for (int e = 1; e <= 5; e++)
            {
                int n = Array.FindAll(d.elements, x => x == e).Length; if (n == 0) continue;
                UIKit.Icon(row, UIKit.ElementIcon(e), 26, ElementalStyle.UIColor(e));
                UIKit.Size(UIKit.Label(row, "Count", n.ToString(), 24, UIKit.Muted), -1, n > 9 ? 32 : 22);
            }
        }
        Select(-1);
    }

    public static string Name(DeckSlot d, int index) { return string.IsNullOrEmpty(d.name) ? "Deck " + (index + 1) : d.name; }

    /// <summary>Highlight one deck in gold, and optionally a second in violet (Player 2's pick).</summary>
    public void Select(int first, int second = -1)
    {
        for (int i = 0; i < 9; i++) UIKit.Mark(tiles[i], i == first || i == second, i == first ? ElementalStyle.WhiteArmy : ElementalStyle.BlackArmy);
    }

    public Button First { get { for (int i = 0; i < 9; i++) if (!data.slots[i].isEmpty) return tiles[i]; return tiles[0]; } }
}
